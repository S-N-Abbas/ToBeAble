using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Core.Staff;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.ClassGroups;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public GroupInput Input { get; set; } = new();
    public IReadOnlyList<SelectListItem> Teachers { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var year = DateTime.Today.Year;
        Input.AcademicYear = $"{year}-{year + 1}";
        await LoadTeachersAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (ModelState.IsValid && await db.ClassGroups.AnyAsync(x => x.Name == Input.Name.Trim() && x.AcademicYear == Input.AcademicYear.Trim(), cancellationToken))
            ModelState.AddModelError("Input.Name", "A class or group with this name already exists for this academic year.");
        if (Input.LeadTeacherId is Guid teacherId && !await IsTeacherAsync(teacherId, cancellationToken))
            ModelState.AddModelError("Input.LeadTeacherId", "Select an active teacher or special educator.");
        if (!ModelState.IsValid) { await LoadTeachersAsync(cancellationToken); return Page(); }
        var now = DateTime.UtcNow;
        var group = new ClassGroup { Name = Input.Name.Trim(), AcademicYear = Input.AcademicYear.Trim(), Type = Input.Type, LeadTeacherId = Input.LeadTeacherId, Capacity = Input.Capacity, IsActive = true, Notes = Clean(Input.Notes), CreatedAtUtc = now, UpdatedAtUtc = now };
        db.ClassGroups.Add(group);
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Class or group created.";
        return RedirectToPage("Details", new { id = group.Id });
    }

    private async Task LoadTeachersAsync(CancellationToken token) => Teachers = await db.StaffMembers.AsNoTracking()
        .Where(x => x.Status == StaffStatus.Active && (x.Role == StaffRole.Teacher || x.Role == StaffRole.SpecialEducator))
        .OrderBy(x => x.FullName).Select(x => new SelectListItem($"{x.FullName} · {x.StaffNumber}", x.Id.ToString())).ToListAsync(token);
    private Task<bool> IsTeacherAsync(Guid id, CancellationToken token) => db.StaffMembers.AnyAsync(x => x.Id == id && x.Status == StaffStatus.Active && (x.Role == StaffRole.Teacher || x.Role == StaffRole.SpecialEducator), token);
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class GroupInput
    {
        [Required, StringLength(120)] public string Name { get; set; } = string.Empty;
        [Required, StringLength(32)] public string AcademicYear { get; set; } = string.Empty;
        public ClassGroupType Type { get; set; }
        public Guid? LeadTeacherId { get; set; }
        [Range(1, 10000)] public int? Capacity { get; set; }
        [StringLength(2000)] public string? Notes { get; set; }
    }
}
