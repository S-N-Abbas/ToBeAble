using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students.Progress;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public ProgressInput Input { get; set; } = new();
    public Student Student { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid studentId, CancellationToken cancellationToken)
    {
        if (!await LoadStudentAsync(studentId, cancellationToken)) return NotFound();
        Input.RecordedOn = DateOnly.FromDateTime(DateTime.Today);
        Input.Outcome = ProgressOutcome.Emerging;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid studentId, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            if (!await LoadStudentAsync(studentId, cancellationToken)) return NotFound();
            return Page();
        }
        if (Input.RecordedOn is null) ModelState.AddModelError("Input.RecordedOn", "Enter the observation date.");
        if (Input.ReviewDate is not null && Input.RecordedOn is not null && Input.ReviewDate < Input.RecordedOn)
            ModelState.AddModelError("Input.ReviewDate", "Review date cannot be earlier than the observation date.");
        if (!ModelState.IsValid)
        {
            if (!await LoadStudentAsync(studentId, cancellationToken)) return NotFound();
            return Page();
        }
        if (!await db.Students.AnyAsync(x => x.Id == studentId, cancellationToken)) return NotFound();

        db.StudentProgressEntries.Add(new StudentProgressEntry
        {
            StudentId = studentId,
            RecordedOn = Input.RecordedOn!.Value,
            Domain = Input.Domain,
            Goal = Input.Goal.Trim(),
            Observation = Input.Observation.Trim(),
            SupportsTried = Clean(Input.SupportsTried),
            Outcome = Input.Outcome,
            NextSteps = Clean(Input.NextSteps),
            ReviewDate = Input.ReviewDate,
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Progress entry added to the student record.";
        return RedirectToPage("Index", new { id = studentId });
    }

    private async Task<bool> LoadStudentAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(x => x.Id == studentId, cancellationToken);
        if (student is null) return false;
        Student = student;
        return true;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class ProgressInput
    {
        public DateOnly? RecordedOn { get; set; }
        public ProgressDomain Domain { get; set; }
        [Required, StringLength(300)] public string Goal { get; set; } = string.Empty;
        [Required, StringLength(4000)] public string Observation { get; set; } = string.Empty;
        [StringLength(2000)] public string? SupportsTried { get; set; }
        public ProgressOutcome Outcome { get; set; }
        [StringLength(2000)] public string? NextSteps { get; set; }
        public DateOnly? ReviewDate { get; set; }
    }
}