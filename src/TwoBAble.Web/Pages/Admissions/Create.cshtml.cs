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

    public int Step { get; private set; } = 1;

    public async Task<IActionResult> OnGetAsync(Guid? id, int? step, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            Input.ApplicationDate = DateOnly.FromDateTime(DateTime.Today);
            Input.FeeCategory = FeeCategory.SelfPaying;
            Input.PermanentSame = true;
            return Page();
        }

        Existing = await db.AdmissionApplications.Include(x => x.Documents)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (Existing is null) return NotFound();
        var maxStep = Existing.Status == AdmissionStatus.Draft ? Math.Min(Existing.CompletedStep + 1, 9) : 9;
        Step = Math.Clamp(step ?? (Existing.Status == AdmissionStatus.Draft ? Existing.CurrentStep : 1), 1, maxStep);
        CopyToInput(Existing);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid? id, int step, string? command, CancellationToken cancellationToken)
    {
        if (step is < 1 or > 9 || (id is null && step != 1)) return BadRequest();
        command ??= "next";
        if (command is not ("next" or "back" or "exit" or "submit" or "finish")) return BadRequest();
        if ((command is "submit" or "finish") && step != 9) return BadRequest();

        var app = id is null ? null : await db.AdmissionApplications.Include(x => x.Documents)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (id is not null && app is null) return NotFound();
        if (app?.Status == AdmissionStatus.Draft && step > Math.Min(app.CompletedStep + 1, 9)) return BadRequest();

        Step = step;
        Existing = app;
        var posted = Input;
        if (step == 9 && app is not null)
        {
            CopyToInput(app);
            if (command is "submit" or "finish")
            {
                foreach (var requiredStep in new[] { 1, 3, 4, 7, 8 })
                    ValidateStep(requiredStep, Input, app);
            }
        }
        else
        {
            if (command == "next") ValidateStep(step, posted, app);
            ValidateUploads();
        }
        if (!ModelState.IsValid) return Page();

        if (app is null)
        {
            app = new AdmissionApplication
            {
                ApplicationNumber = await NextNumberAsync("admission_application_number_seq", "2BA-APP", cancellationToken),
                ApplicationDate = DateOnly.FromDateTime(DateTime.Today),
                CreatedAtUtc = DateTime.UtcNow,
                CreatedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            };
            db.AdmissionApplications.Add(app);
            Input = posted;
        }
        else if (step != 9)
        {
            CopyToInput(app);
            CopyStep(posted, Input, step);
        }

        if (step != 9) MapToEntity(Input, app);
        var destination = command switch
        {
            "next" => Math.Min(step + 1, 9),
            "back" => Math.Max(step - 1, 1),
            _ => step
        };
        if (app.Status == AdmissionStatus.Draft)
        {
            app.CurrentStep = destination;
            if (command == "next") app.CompletedStep = Math.Max(app.CompletedStep, step);
            if (command == "submit" && step == 9)
            {
                app.Status = AdmissionStatus.Submitted;
                app.CompletedStep = 8;
            }
        }
        app.UpdatedAtUtc = DateTime.UtcNow;

        var newFiles = new List<string>();
        try
        {
            if (step == 1)
                await SaveUploadAsync(app, posted.ChildPhotograph, AdmissionDocumentType.ChildPhotograph, newFiles, cancellationToken);
            if (step == 8)
            {
                await SaveUploadAsync(app, posted.BirthCertificate, AdmissionDocumentType.BirthCertificate, newFiles, cancellationToken);
                await SaveUploadAsync(app, posted.MedicalReport, AdmissionDocumentType.DisabilityOrMedicalReport, newFiles, cancellationToken);
                await SaveUploadAsync(app, posted.AddressProof, AdmissionDocumentType.AddressProof, newFiles, cancellationToken);
                await SaveUploadAsync(app, posted.IncomeProof, AdmissionDocumentType.IncomeProof, newFiles, cancellationToken);
                await SaveUploadAsync(app, posted.PreviousSchoolRecord, AdmissionDocumentType.PreviousSchoolRecord, newFiles, cancellationToken);
                await SaveUploadAsync(app, posted.ImmunisationRecord, AdmissionDocumentType.ImmunisationRecord, newFiles, cancellationToken);
            }
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidDataException ex)
        {
            foreach (var file in newFiles) if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
        catch (DbUpdateConcurrencyException)
        {
            foreach (var file in newFiles) if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            ModelState.AddModelError(string.Empty, "The admission changed or was removed. Reload it before trying again.");
            return Page();
        }
        catch
        {
            foreach (var file in newFiles) if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            throw;
        }

        if (command is "exit" or "submit" or "finish")
        {
            TempData["SuccessMessage"] = command == "submit" && app.Status == AdmissionStatus.Submitted
                ? "Admission submitted for review. A Student ID will be assigned after approval."
                : "Admission changes saved.";
            return RedirectToPage("Details", new { id = app.Id });
        }

        TempData["SuccessMessage"] = "Step saved.";
        return RedirectToPage(new { id = app.Id, step = destination });
    }

    private void ValidateStep(int step, AdmissionInput input, AdmissionApplication? app)
    {
        if (step == 1)
        {
            if (string.IsNullOrWhiteSpace(input.AcademicYear)) ModelState.AddModelError("Input.AcademicYear", "Academic year is required.");
            if (string.IsNullOrWhiteSpace(input.ChildFullName)) ModelState.AddModelError("Input.ChildFullName", "Child's full name is required.");
            if (input.DateOfBirth is null || input.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError("Input.DateOfBirth", "Enter a valid date of birth.");
        }
        if (step == 3)
        {
            if (string.IsNullOrWhiteSpace(input.FatherMobile) && string.IsNullOrWhiteSpace(input.MotherMobile) &&
                (!input.HasSeparateGuardian || string.IsNullOrWhiteSpace(input.GuardianMobile)))
                ModelState.AddModelError(string.Empty, "Enter at least one parent or guardian phone number.");
            if (input.HasSeparateGuardian && (string.IsNullOrWhiteSpace(input.GuardianName) || string.IsNullOrWhiteSpace(input.GuardianMobile)))
                ModelState.AddModelError("Input.GuardianName", "Enter the legal guardian's name and mobile number.");
        }
        if (step == 4 && (string.IsNullOrWhiteSpace(input.ResidentialAddress) || string.IsNullOrWhiteSpace(input.ResidentialCity)))
            ModelState.AddModelError("Input.ResidentialAddress", "Residential address and city are required.");
        if (step == 7 && (!input.InformationDeclaredTrue || string.IsNullOrWhiteSpace(input.SignatoryName) || input.DeclarationDate is null))
            ModelState.AddModelError(string.Empty, "Complete the declaration and signature details.");
        if (step == 8 && app?.RequestedFeeCategory != FeeCategory.SelfPaying &&
            !(app?.Documents.Any(x => x.DocumentType == AdmissionDocumentType.IncomeProof) ?? false) && !(input.IncomeProof?.Length > 0))
            ModelState.AddModelError(string.Empty, "Income proof is required for supported-fee categories.");
    }

    private static void CopyStep(AdmissionInput source, AdmissionInput target, int step)
    {
        switch (step)
        {
            case 1:
                target.AcademicYear = source.AcademicYear;
                target.ChildFullName = source.ChildFullName;
                target.DateOfBirth = source.DateOfBirth;
                target.Gender = source.Gender;
                target.BloodGroup = source.BloodGroup;
                target.Nationality = source.Nationality;
                target.Religion = source.Religion;
                break;
            case 2:
                target.PrimaryDiagnosis = source.PrimaryDiagnosis;
                target.OtherDiagnosis = source.OtherDiagnosis;
                target.AssociatedConditions = source.AssociatedConditions;
                target.DiagnosisDate = source.DiagnosisDate;
                target.Severity = source.Severity;
                target.CurrentTherapies = source.CurrentTherapies;
                target.CurrentMedications = source.CurrentMedications;
                target.AssistiveDevices = source.AssistiveDevices;
                target.AllergiesAndMedicalAlerts = source.AllergiesAndMedicalAlerts;
                target.EmergencyMedicalInformation = source.EmergencyMedicalInformation;
                target.PreferredHospital = source.PreferredHospital;
                break;
            case 3:
                target.FatherName = source.FatherName;
                target.FatherOccupation = source.FatherOccupation;
                target.FatherMobile = source.FatherMobile;
                target.FatherEmail = source.FatherEmail;
                target.MotherName = source.MotherName;
                target.MotherOccupation = source.MotherOccupation;
                target.MotherMobile = source.MotherMobile;
                target.MotherEmail = source.MotherEmail;
                target.HasSeparateGuardian = source.HasSeparateGuardian;
                target.GuardianName = source.GuardianName;
                target.GuardianRelationship = source.GuardianRelationship;
                target.GuardianMobile = source.GuardianMobile;
                target.GuardianEmail = source.GuardianEmail;
                break;
            case 4:
                target.ResidentialAddress = source.ResidentialAddress;
                target.ResidentialCity = source.ResidentialCity;
                target.ResidentialProvince = source.ResidentialProvince;
                target.ResidentialPostalCode = source.ResidentialPostalCode;
                target.PermanentSame = source.PermanentSame;
                target.PermanentAddress = source.PermanentAddress;
                target.PermanentCity = source.PermanentCity;
                target.PermanentProvince = source.PermanentProvince;
                target.PermanentPostalCode = source.PermanentPostalCode;
                target.PreferredContactPerson = source.PreferredContactPerson;
                target.PreferredContactNumber = source.PreferredContactNumber;
                target.CommunicationMode = source.CommunicationMode;
                target.FeeCategory = source.FeeCategory;
                target.FamilyIncomeSource = source.FamilyIncomeSource;
                target.SupportEvidenceNotes = source.SupportEvidenceNotes;
                break;
            case 5:
                target.SiblingCount = source.SiblingCount;
                target.SiblingDetails = source.SiblingDetails;
                target.HasSiblingAtSchool = source.HasSiblingAtSchool;
                target.EnrolledSiblingDetails = source.EnrolledSiblingDetails;
                break;
            case 6:
                target.PreviousInstitution = source.PreviousInstitution;
                target.ReasonForLeaving = source.ReasonForLeaving;
                target.DevelopmentalHistory = source.DevelopmentalHistory;
                target.BehaviouralConcerns = source.BehaviouralConcerns;
                break;
            case 7:
                target.MedicalEmergencyConsent = source.MedicalEmergencyConsent;
                target.PhotoVideoConsent = source.PhotoVideoConsent;
                target.TherapistInformationSharingConsent = source.TherapistInformationSharingConsent;
                target.InformationDeclaredTrue = source.InformationDeclaredTrue;
                target.SignatoryName = source.SignatoryName;
                target.DeclarationDate = source.DeclarationDate;
                target.OtherInformation = source.OtherInformation;
                break;
        }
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
