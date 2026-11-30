using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class EditModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public StudentInput Input { get; set; } = new();
    public Student Student { get; private set; } = null!;
    public IReadOnlyList<SelectListItem> ClassGroups { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) return NotFound();
        Input = new StudentInput
        {
            FullName = Student.FullName,
            PreferredName = Student.PreferredName,
            DateOfBirth = Student.DateOfBirth,
            AdmissionDate = Student.AdmissionDate,
            Status = Student.Status,
            ClassGroupId = Student.ClassPlacements.SingleOrDefault(x => x.EndDate is null)?.ClassGroupId,
            ClassChangeDate = DateOnly.FromDateTime(DateTime.Today)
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

        var student = await db.Students.Include(x => x.ClassPlacements).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (student is null) return NotFound();
        var currentPlacement = student.ClassPlacements.SingleOrDefault(x => x.EndDate is null);
        if (Input.ClassGroupId is Guid groupId)
        {
            var selectedGroup = await db.ClassGroups.SingleOrDefaultAsync(x => x.Id == groupId, cancellationToken);
            if (selectedGroup is null || (!selectedGroup.IsActive && currentPlacement?.ClassGroupId != groupId))
                ModelState.AddModelError("Input.ClassGroupId", "Select an active class or group.");
        }
        if (currentPlacement?.ClassGroupId != Input.ClassGroupId && currentPlacement is not null && Input.ClassChangeDate <= currentPlacement.StartDate)
            ModelState.AddModelError("Input.ClassChangeDate", "The change date must be after the current assignment began.");
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            return Page();
        }
        student.FullName = Input.FullName.Trim();
        student.PreferredName = Clean(Input.PreferredName);
        student.DateOfBirth = Input.DateOfBirth;
        student.AdmissionDate = Input.AdmissionDate;
        student.Status = Input.Status;
        if (currentPlacement?.ClassGroupId != Input.ClassGroupId)
        {
            if (currentPlacement is not null) currentPlacement.EndDate = Input.ClassChangeDate.AddDays(-1);
            if (Input.ClassGroupId is Guid nextGroupId)
                student.ClassPlacements.Add(new StudentClassPlacement
                {
                    StudentId = student.Id,
                    ClassGroupId = nextGroupId,
                    StartDate = Input.ClassChangeDate
                });
        }
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Student profile updated.";
        return RedirectToPage("Details", new { id });
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking()
            .Include(x => x.ClassPlacements.Where(p => p.EndDate == null))
            .ThenInclude(x => x.ClassGroup)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (student is null) return false;
        Student = student;
        ClassGroups = await db.ClassGroups.AsNoTracking()
            .Where(x => x.IsActive || x.StudentPlacements.Any(p => p.StudentId == id && p.EndDate == null))
            .OrderByDescending(x => x.AcademicYear).ThenBy(x => x.Name)
            .Select(x => new SelectListItem($"{x.Name} · {x.AcademicYear}", x.Id.ToString()))
            .ToListAsync(cancellationToken);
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
        public Guid? ClassGroupId { get; set; }
        [DataType(DataType.Date)] public DateOnly ClassChangeDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    }
}
