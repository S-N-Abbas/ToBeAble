using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class EditModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public StudentInput Input { get; set; } = new();
    public Student Student { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) return NotFound();
        Input = new StudentInput
        {
            FullName = Student.FullName,
            PreferredName = Student.PreferredName,
            DateOfBirth = Student.DateOfBirth,
            AdmissionDate = Student.AdmissionDate,
            Status = Student.Status
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            return Page();
        }

        var student = await db.Students.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (student is null) return NotFound();
        student.FullName = Input.FullName.Trim();
        student.PreferredName = Clean(Input.PreferredName);
        student.DateOfBirth = Input.DateOfBirth;
        student.AdmissionDate = Input.AdmissionDate;
        student.Status = Input.Status;
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Student profile updated.";
        return RedirectToPage("Details", new { id });
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (student is null) return false;
        Student = student;
        return true;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class StudentInput
    {
        [Required, StringLength(160)] public string FullName { get; set; } = string.Empty;
        [StringLength(100)] public string? PreferredName { get; set; }
        [DataType(DataType.Date)] public DateOnly? DateOfBirth { get; set; }
        [DataType(DataType.Date)] public DateOnly AdmissionDate { get; set; }
        public StudentStatus Status { get; set; }
    }
}
