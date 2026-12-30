using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Admissions;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Admissions;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel(SchoolDbContext db, IWebHostEnvironment environment) : PageModel
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];

    [BindProperty] public AdmissionInput Input { get; set; } = new();
    public AdmissionApplication? Existing { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            Input.ApplicationDate = DateOnly.FromDateTime(DateTime.Today);
            Input.FeeCategory = FeeCategory.SelfPaying;
            Input.PermanentSame = true;
            return Page();
        }

        Existing = await db.AdmissionApplications.Include(x => x.Documents).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (Existing is null) return NotFound();
        CopyToInput(Existing);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid? id, string command, CancellationToken cancellationToken)
    {
        var app = id is null ? null : await db.AdmissionApplications.Include(x => x.Documents).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (id is not null && app is null) return NotFound();
        var isDraft = command == "draft" && (app is null || app.Status == AdmissionStatus.Draft);
        if (isDraft) ModelState.Clear();
        else if (!ModelState.IsValid) { Existing = app; return Page(); }

        if (!isDraft)
        {
            if (string.IsNullOrWhiteSpace(Input.AcademicYear)) ModelState.AddModelError("Input.AcademicYear", "Academic year is required before submission.");
            if (string.IsNullOrWhiteSpace(Input.ChildFullName)) ModelState.AddModelError("Input.ChildFullName", "Child's full name is required before submission.");
            if (Input.DateOfBirth is null) ModelState.AddModelError("Input.DateOfBirth", "Date of birth is required before submission.");
            if (string.IsNullOrWhiteSpace(Input.ResidentialAddress) || string.IsNullOrWhiteSpace(Input.ResidentialCity)) ModelState.AddModelError("Input.ResidentialAddress", "Residential address and city are required.");
            if (string.IsNullOrWhiteSpace(Input.FatherMobile) && string.IsNullOrWhiteSpace(Input.MotherMobile) && string.IsNullOrWhiteSpace(Input.GuardianMobile)) ModelState.AddModelError(string.Empty, "Enter at least one parent or guardian phone number.");
            if (Input.HasSeparateGuardian && (string.IsNullOrWhiteSpace(Input.GuardianName) || string.IsNullOrWhiteSpace(Input.GuardianMobile))) ModelState.AddModelError("Input.GuardianName", "Enter the legal guardian's name and mobile number.");
            if (Input.FeeCategory != FeeCategory.SelfPaying && Input.IncomeProof is null && !(app?.Documents.Any(x => x.DocumentType == AdmissionDocumentType.IncomeProof) ?? false)) ModelState.AddModelError(string.Empty, "Income proof is required for supported-fee categories.");
            if (!Input.InformationDeclaredTrue || string.IsNullOrWhiteSpace(Input.SignatoryName) || Input.DeclarationDate is null) ModelState.AddModelError(string.Empty, "Complete the declaration and signature details before submitting.");
            if (!ModelState.IsValid) { Existing = app; return Page(); }
        }

        ValidateUploads();
        if (!ModelState.IsValid) { Existing = app; return Page(); }

        app ??= new AdmissionApplication
        {
            ApplicationNumber = await NextNumberAsync("admission_application_number_seq", "2BA-APP", cancellationToken),
            ApplicationDate = DateOnly.FromDateTime(DateTime.Today),
            AcademicYear = null!,
            ChildFullName = null!,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
        };
        MapToEntity(Input, app);
        var shouldSubmit = app.Status == AdmissionStatus.Draft && !isDraft;
        if (shouldSubmit) app.Status = AdmissionStatus.Submitted;
        app.UpdatedAtUtc = DateTime.UtcNow;
        if (id is null) db.AdmissionApplications.Add(app);

        var newFiles = new List<string>();
        try
        {
            await SaveUploadAsync(app, Input.ChildPhotograph, AdmissionDocumentType.ChildPhotograph, newFiles, cancellationToken);
            await SaveUploadAsync(app, Input.BirthCertificate, AdmissionDocumentType.BirthCertificate, newFiles, cancellationToken);
            await SaveUploadAsync(app, Input.MedicalReport, AdmissionDocumentType.DisabilityOrMedicalReport, newFiles, cancellationToken);
            await SaveUploadAsync(app, Input.AddressProof, AdmissionDocumentType.AddressProof, newFiles, cancellationToken);
            await SaveUploadAsync(app, Input.IncomeProof, AdmissionDocumentType.IncomeProof, newFiles, cancellationToken);
            await SaveUploadAsync(app, Input.PreviousSchoolRecord, AdmissionDocumentType.PreviousSchoolRecord, newFiles, cancellationToken);
            await SaveUploadAsync(app, Input.ImmunisationRecord, AdmissionDocumentType.ImmunisationRecord, newFiles, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidDataException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            foreach (var file in newFiles) System.IO.File.Delete(file);
            Existing = app;
            return Page();
        }
        catch (DbUpdateConcurrencyException)
        {
            foreach (var file in newFiles) if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            ModelState.AddModelError(string.Empty, "This admission could not be saved because the record changed or was removed. Reload the admission before trying again.");
            Existing = app;
            return Page();
        }
        catch
        {
            foreach (var file in newFiles) if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            throw;
        }

        TempData["SuccessMessage"] = isDraft
            ? "Draft saved. No Student ID has been assigned."
            : shouldSubmit
                ? "Form saved and submitted for review. No Student ID has been assigned."
                : "Admission details updated. The existing admission status was kept.";
        return RedirectToPage("Details", new { id = app.Id });
    }

    private void ValidateUploads()
    {
        foreach (var upload in new[] { Input.ChildPhotograph, Input.BirthCertificate, Input.MedicalReport, Input.AddressProof, Input.IncomeProof, Input.PreviousSchoolRecord, Input.ImmunisationRecord })
        {
            if (upload is null || upload.Length == 0) continue;
            var extension = Path.GetExtension(upload.FileName).ToLowerInvariant();
            if (upload.Length > MaxFileBytes) ModelState.AddModelError(string.Empty, $"{Path.GetFileName(upload.FileName)}: file must be 10 MB or smaller.");
            if (!AllowedExtensions.Contains(extension)) ModelState.AddModelError(string.Empty, $"{Path.GetFileName(upload.FileName)}: only PDF, JPG, and PNG files are accepted.");
            if (Input.ChildPhotograph == upload && extension == ".pdf") ModelState.AddModelError(string.Empty, "Child photograph must be a JPG or PNG image.");
        }
    }

    private async Task<string> NextNumberAsync(string sequence, string prefix, CancellationToken cancellationToken)
    {
        var sql = sequence switch
        {
            "admission_application_number_seq" => "SELECT nextval('admission_application_number_seq') AS \"Value\"",
            _ => throw new ArgumentOutOfRangeException(nameof(sequence))
        };
        var next = await db.Database.SqlQueryRaw<long>(sql).SingleAsync(cancellationToken);
        return $"{prefix}-{DateTime.UtcNow.Year}-{next:D6}";
    }

    private async Task SaveUploadAsync(AdmissionApplication app, IFormFile? upload, AdmissionDocumentType type, List<string> created, CancellationToken ct)
    {
        if (upload is null || upload.Length == 0) return;
        if (upload.Length > MaxFileBytes) throw new InvalidDataException($"{type}: file must be 10 MB or smaller.");
        var extension = Path.GetExtension(upload.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension)) throw new InvalidDataException($"{type}: only PDF, JPG, and PNG files are accepted.");
        if (type == AdmissionDocumentType.ChildPhotograph && extension == ".pdf") throw new InvalidDataException("Child photograph must be a JPG or PNG image.");
        var safeName = $"{Guid.NewGuid():N}{extension}";
        var folder = Path.Combine(environment.ContentRootPath, "App_Data", "AdmissionDocuments");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, safeName);
        await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
        {
            created.Add(path);
            await upload.CopyToAsync(stream, ct);
        }
        var document = new AdmissionDocument
        {
            AdmissionApplicationId = app.Id,
            DocumentType = type,
            OriginalFileName = Path.GetFileName(upload.FileName)[..Math.Min(Path.GetFileName(upload.FileName).Length, 255)],
            StorageFileName = safeName,
            ContentType = extension switch { ".pdf" => "application/pdf", ".png" => "image/png", _ => "image/jpeg" },
            FileLength = upload.Length,
            UploadedAtUtc = DateTime.UtcNow,
            UploadedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
        };
        app.Documents.Add(document);
        db.AdmissionDocuments.Add(document);
    }

    private static void MapToEntity(AdmissionInput x, AdmissionApplication a)
    {
        a.AcademicYear = Clean(x.AcademicYear);
        a.ChildFullName = Clean(x.ChildFullName);
        a.DateOfBirth = x.DateOfBirth;
        a.Gender = Clean(x.Gender); a.BloodGroup = Clean(x.BloodGroup); a.Nationality = Clean(x.Nationality); a.Religion = Clean(x.Religion);
        a.PrimaryDiagnosis = Clean(x.PrimaryDiagnosis); a.OtherDiagnosis = Clean(x.OtherDiagnosis); a.AssociatedConditions = Clean(x.AssociatedConditions); a.DiagnosisDate = x.DiagnosisDate; a.Severity = x.Severity;
        a.CurrentTherapies = Clean(x.CurrentTherapies); a.CurrentMedications = Clean(x.CurrentMedications); a.AssistiveDevices = Clean(x.AssistiveDevices); a.AllergiesAndMedicalAlerts = Clean(x.AllergiesAndMedicalAlerts); a.EmergencyMedicalInformation = Clean(x.EmergencyMedicalInformation); a.PreferredHospital = Clean(x.PreferredHospital);
        a.FatherName = Clean(x.FatherName); a.FatherOccupation = Clean(x.FatherOccupation); a.FatherMobile = Clean(x.FatherMobile); a.FatherEmail = Clean(x.FatherEmail);
        a.MotherName = Clean(x.MotherName); a.MotherOccupation = Clean(x.MotherOccupation); a.MotherMobile = Clean(x.MotherMobile); a.MotherEmail = Clean(x.MotherEmail);
        a.HasSeparateLegalGuardian = x.HasSeparateGuardian; a.GuardianName = Clean(x.GuardianName); a.GuardianRelationship = Clean(x.GuardianRelationship); a.GuardianMobile = Clean(x.GuardianMobile); a.GuardianEmail = Clean(x.GuardianEmail);
        a.ResidentialAddress = Clean(x.ResidentialAddress); a.ResidentialCity = Clean(x.ResidentialCity); a.ResidentialProvince = Clean(x.ResidentialProvince); a.ResidentialPostalCode = Clean(x.ResidentialPostalCode);
        a.PermanentAddressSameAsResidential = x.PermanentSame; a.PermanentAddress = x.PermanentSame ? null : Clean(x.PermanentAddress); a.PermanentCity = x.PermanentSame ? null : Clean(x.PermanentCity); a.PermanentProvince = x.PermanentSame ? null : Clean(x.PermanentProvince); a.PermanentPostalCode = x.PermanentSame ? null : Clean(x.PermanentPostalCode);
        a.PreferredContactPerson = Clean(x.PreferredContactPerson); a.PreferredContactNumber = Clean(x.PreferredContactNumber); a.PreferredCommunicationMode = x.CommunicationMode;
        a.RequestedFeeCategory = x.FeeCategory; a.FamilyIncomeSource = Clean(x.FamilyIncomeSource); a.SupportEvidenceNotes = Clean(x.SupportEvidenceNotes); a.SiblingCount = x.SiblingCount; a.SiblingDetails = Clean(x.SiblingDetails); a.HasSiblingAtSchool = x.HasSiblingAtSchool; a.EnrolledSiblingDetails = Clean(x.EnrolledSiblingDetails);
        a.PreviousInstitution = Clean(x.PreviousInstitution); a.ReasonForLeaving = Clean(x.ReasonForLeaving); a.DevelopmentalHistory = Clean(x.DevelopmentalHistory); a.BehaviouralConcerns = Clean(x.BehaviouralConcerns);
        a.MedicalEmergencyConsent = x.MedicalEmergencyConsent; a.PhotoVideoConsent = x.PhotoVideoConsent; a.TherapistInformationSharingConsent = x.TherapistInformationSharingConsent; a.InformationDeclaredTrue = x.InformationDeclaredTrue; a.SignatoryName = Clean(x.SignatoryName); a.DeclarationDate = x.DeclarationDate; a.OtherInformation = Clean(x.OtherInformation);
    }

    private void CopyToInput(AdmissionApplication a)
    {
        Input = new AdmissionInput {
            ApplicationDate=a.ApplicationDate, AcademicYear=a.AcademicYear, ChildFullName=a.ChildFullName, DateOfBirth=a.DateOfBirth, Gender=a.Gender, BloodGroup=a.BloodGroup, Nationality=a.Nationality, Religion=a.Religion,
            PrimaryDiagnosis=a.PrimaryDiagnosis, OtherDiagnosis=a.OtherDiagnosis, AssociatedConditions=a.AssociatedConditions, DiagnosisDate=a.DiagnosisDate, Severity=a.Severity, CurrentTherapies=a.CurrentTherapies, CurrentMedications=a.CurrentMedications, AssistiveDevices=a.AssistiveDevices, AllergiesAndMedicalAlerts=a.AllergiesAndMedicalAlerts, EmergencyMedicalInformation=a.EmergencyMedicalInformation, PreferredHospital=a.PreferredHospital,
            FatherName=a.FatherName, FatherOccupation=a.FatherOccupation, FatherMobile=a.FatherMobile, FatherEmail=a.FatherEmail, MotherName=a.MotherName, MotherOccupation=a.MotherOccupation, MotherMobile=a.MotherMobile, MotherEmail=a.MotherEmail, HasSeparateGuardian=a.HasSeparateLegalGuardian, GuardianName=a.GuardianName, GuardianRelationship=a.GuardianRelationship, GuardianMobile=a.GuardianMobile, GuardianEmail=a.GuardianEmail,
            ResidentialAddress=a.ResidentialAddress, ResidentialCity=a.ResidentialCity, ResidentialProvince=a.ResidentialProvince, ResidentialPostalCode=a.ResidentialPostalCode, PermanentSame=a.PermanentAddressSameAsResidential, PermanentAddress=a.PermanentAddress, PermanentCity=a.PermanentCity, PermanentProvince=a.PermanentProvince, PermanentPostalCode=a.PermanentPostalCode, PreferredContactPerson=a.PreferredContactPerson, PreferredContactNumber=a.PreferredContactNumber, CommunicationMode=a.PreferredCommunicationMode,
            FeeCategory=a.RequestedFeeCategory, FamilyIncomeSource=a.FamilyIncomeSource, SupportEvidenceNotes=a.SupportEvidenceNotes, SiblingCount=a.SiblingCount, SiblingDetails=a.SiblingDetails, HasSiblingAtSchool=a.HasSiblingAtSchool, EnrolledSiblingDetails=a.EnrolledSiblingDetails,
            PreviousInstitution=a.PreviousInstitution, ReasonForLeaving=a.ReasonForLeaving, DevelopmentalHistory=a.DevelopmentalHistory, BehaviouralConcerns=a.BehaviouralConcerns, MedicalEmergencyConsent=a.MedicalEmergencyConsent, PhotoVideoConsent=a.PhotoVideoConsent, TherapistInformationSharingConsent=a.TherapistInformationSharingConsent, InformationDeclaredTrue=a.InformationDeclaredTrue, SignatoryName=a.SignatoryName, DeclarationDate=a.DeclarationDate, OtherInformation=a.OtherInformation
        };
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class AdmissionInput
    {
        public DateOnly ApplicationDate { get; set; }
        [StringLength(32)] public string? AcademicYear { get; set; }
        [StringLength(160)] public string? ChildFullName { get; set; }
        [DataType(DataType.Date)] public DateOnly? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? BloodGroup { get; set; }
        public string? Nationality { get; set; }
        public string? Religion { get; set; }
        public string? PrimaryDiagnosis { get; set; }
        public string? OtherDiagnosis { get; set; }
        public string? AssociatedConditions { get; set; }
        [DataType(DataType.Date)] public DateOnly? DiagnosisDate { get; set; }
        public DisabilitySeverity? Severity { get; set; }
        public string? CurrentTherapies { get; set; }
        public string? CurrentMedications { get; set; }
        public string? AssistiveDevices { get; set; }
        public string? AllergiesAndMedicalAlerts { get; set; }
        public string? EmergencyMedicalInformation { get; set; }
        public string? PreferredHospital { get; set; }
        public string? FatherName { get; set; }
        public string? FatherOccupation { get; set; }
        [Phone] public string? FatherMobile { get; set; }
        [EmailAddress] public string? FatherEmail { get; set; }
        public string? MotherName { get; set; }
        public string? MotherOccupation { get; set; }
        [Phone] public string? MotherMobile { get; set; }
        [EmailAddress] public string? MotherEmail { get; set; }
        public bool HasSeparateGuardian { get; set; }
        public string? GuardianName { get; set; }
        public string? GuardianRelationship { get; set; }
        [Phone] public string? GuardianMobile { get; set; }
        [EmailAddress] public string? GuardianEmail { get; set; }
        public string? ResidentialAddress { get; set; }
        public string? ResidentialCity { get; set; }
        public string? ResidentialProvince { get; set; }
        public string? ResidentialPostalCode { get; set; }
        public bool PermanentSame { get; set; } = true;
        public string? PermanentAddress { get; set; }
        public string? PermanentCity { get; set; }
        public string? PermanentProvince { get; set; }
        public string? PermanentPostalCode { get; set; }
        public string? PreferredContactPerson { get; set; }
        [Phone] public string? PreferredContactNumber { get; set; }
        public CommunicationMode? CommunicationMode { get; set; }
        public FeeCategory FeeCategory { get; set; } = FeeCategory.SelfPaying;
        public string? FamilyIncomeSource { get; set; }
        public string? SupportEvidenceNotes { get; set; }
        [Range(0, 30)] public int? SiblingCount { get; set; }
        public string? SiblingDetails { get; set; }
        public bool HasSiblingAtSchool { get; set; }
        public string? EnrolledSiblingDetails { get; set; }
        public string? PreviousInstitution { get; set; }
        public string? ReasonForLeaving { get; set; }
        public string? DevelopmentalHistory { get; set; }
        public string? BehaviouralConcerns { get; set; }
        public bool MedicalEmergencyConsent { get; set; }
        public MediaConsent PhotoVideoConsent { get; set; }
        public bool TherapistInformationSharingConsent { get; set; }
        public bool InformationDeclaredTrue { get; set; }
        public string? SignatoryName { get; set; }
        [DataType(DataType.Date)] public DateOnly? DeclarationDate { get; set; }
        public string? OtherInformation { get; set; }
        public IFormFile? ChildPhotograph { get; set; }
        public IFormFile? BirthCertificate { get; set; }
        public IFormFile? MedicalReport { get; set; }
        public IFormFile? AddressProof { get; set; }
        public IFormFile? IncomeProof { get; set; }
        public IFormFile? PreviousSchoolRecord { get; set; }
        public IFormFile? ImmunisationRecord { get; set; }
    }
}
