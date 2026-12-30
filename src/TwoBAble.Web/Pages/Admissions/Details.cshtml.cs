using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Admissions;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;
using System.Security.Claims;

namespace TwoBAble.Web.Pages.Admissions;

[Authorize(Policy = "OfficeStaff")]
public sealed class DetailsModel(SchoolDbContext db, IWebHostEnvironment environment) : PageModel
{
    public AdmissionApplication Application { get; private set; } = null!;
    public bool IsAdmin => User.IsInRole("Admin");
    [BindProperty] public string? InterviewNotes { get; set; }
    [BindProperty] public string? AssessmentObservations { get; set; }
    [BindProperty] public string? RecommendedClass { get; set; }
    [BindProperty] public FeeCategory? ApprovedFeeCategory { get; set; }
    [BindProperty] public string? FeeDecisionRemarks { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken) => await LoadAsync(id, cancellationToken) ? Page() : NotFound();

    public async Task<IActionResult> OnGetDownloadAsync(Guid id, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await db.AdmissionDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == documentId && x.AdmissionApplicationId == id, cancellationToken);
        if (document is null) return NotFound();
        var filePath = Path.Combine(environment.ContentRootPath, "App_Data", "AdmissionDocuments", document.StorageFileName);
        if (!System.IO.File.Exists(filePath)) return NotFound();
        return PhysicalFile(filePath, document.ContentType, document.OriginalFileName);
    }

    public async Task<IActionResult> OnGetPhotoAsync(Guid id, CancellationToken cancellationToken)
    {
        var photo = await db.AdmissionDocuments.AsNoTracking()
            .Where(x => x.AdmissionApplicationId == id && x.DocumentType == AdmissionDocumentType.ChildPhotograph)
            .OrderByDescending(x => x.UploadedAtUtc).ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (photo is null) return NotFound();
        var folder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "AdmissionDocuments"));
        var filePath = Path.GetFullPath(Path.Combine(folder, Path.GetFileName(photo.StorageFileName)));
        if (!filePath.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(filePath))
            return NotFound();
        return PhysicalFile(filePath, photo.ContentType);
    }

    public async Task<IActionResult> OnPostSubmitAsync(Guid id, CancellationToken cancellationToken)
    {
        var app = await db.AdmissionApplications.Include(x => x.Documents).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (app is null) return NotFound();
        if (app.Status != AdmissionStatus.Draft) return BadRequest();
        if (string.IsNullOrWhiteSpace(app.AcademicYear) || string.IsNullOrWhiteSpace(app.ChildFullName) || app.DateOfBirth is null || string.IsNullOrWhiteSpace(app.ResidentialAddress))
        {
            TempData["ErrorMessage"] = "Complete the required child, session, birth date, and address fields before submitting.";
            return RedirectToPage(new { id });
        }
        if (!app.InformationDeclaredTrue || string.IsNullOrWhiteSpace(app.SignatoryName) || app.DeclarationDate is null)
        {
            TempData["ErrorMessage"] = "Complete the declaration and signatory details before submitting.";
            return RedirectToPage(new { id });
        }
        if (app.RequestedFeeCategory != FeeCategory.SelfPaying && !app.Documents.Any(x => x.DocumentType == AdmissionDocumentType.IncomeProof))
        {
            TempData["ErrorMessage"] = "Income proof must be attached before submitting a supported-fee request.";
            return RedirectToPage(new { id });
        }
        app.Status = AdmissionStatus.Submitted;
        app.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Form submitted for internal review. Student ID will be assigned only after approval.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostReviewAsync(Guid id, string action, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbid();
        var app = await db.AdmissionApplications.Include(x => x.Documents).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (app is null) return NotFound();
        if (app.Status is AdmissionStatus.Draft or AdmissionStatus.Approved or AdmissionStatus.Rejected) return BadRequest();

        app.InterviewNotes = InterviewNotes?.Trim();
        app.AssessmentObservations = AssessmentObservations?.Trim();
        app.RecommendedClass = RecommendedClass?.Trim();
        app.ApprovedFeeCategory = ApprovedFeeCategory ?? app.RequestedFeeCategory;
        app.FeeDecisionRemarks = FeeDecisionRemarks?.Trim();
        app.ReviewedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        app.ReviewedAtUtc = DateTime.UtcNow;
        app.UpdatedAtUtc = DateTime.UtcNow;

        if (action == "approve")
        {
            if (app.StudentId is null)
            {
                var number = await db.Database.SqlQueryRaw<long>("SELECT nextval('student_number_seq') AS \"Value\"").SingleAsync(cancellationToken);
                var student = new Student
                {
                    StudentNumber = $"2BA-{number:D6}",
                    FullName = app.ChildFullName ?? "Name pending",
                    DateOfBirth = app.DateOfBirth,
                    AdmissionDate = DateOnly.FromDateTime(DateTime.Today),
                    Status = StudentStatus.Active
                };
                AddContact(student, app.FatherName, "Father", app.FatherMobile, app.FatherEmail, true);
                AddContact(student, app.MotherName, "Mother", app.MotherMobile, app.MotherEmail, false);
                if (app.HasSeparateLegalGuardian) AddContact(student, app.GuardianName, app.GuardianRelationship ?? "Legal guardian", app.GuardianMobile, app.GuardianEmail, false);
                db.Students.Add(student);
                app.Student = student;
            }
            app.Status = AdmissionStatus.Approved;
            TempData["SuccessMessage"] = "Admission approved. The permanent Student ID has been assigned.";
        }
        else if (action == "under-review") app.Status = AdmissionStatus.UnderReview;
        else if (action == "waitlist") app.Status = AdmissionStatus.Waitlisted;
        else if (action == "reject") app.Status = AdmissionStatus.Rejected;
        else return BadRequest();

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage(new { id });
    }

    private static void AddContact(Student student, string? name, string relationship, string? phone, string? email, bool primary)
    {
        if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(phone)) return;
        student.Contacts.Add(new StudentContact { FullName = name?.Trim() ?? relationship, Relationship = relationship, PhoneNumber = phone?.Trim() ?? "Not provided", EmailAddress = email?.Trim(), IsPrimaryContact = primary, IsEmergencyContact = primary });
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var app = await db.AdmissionApplications.AsNoTracking().Include(x => x.Documents).Include(x => x.Student)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (app is null) return false;
        Application = app;
        InterviewNotes = app.InterviewNotes;
        AssessmentObservations = app.AssessmentObservations;
        RecommendedClass = app.RecommendedClass;
        ApprovedFeeCategory = app.ApprovedFeeCategory ?? app.RequestedFeeCategory;
        FeeDecisionRemarks = app.FeeDecisionRemarks;
        return true;
    }
}
