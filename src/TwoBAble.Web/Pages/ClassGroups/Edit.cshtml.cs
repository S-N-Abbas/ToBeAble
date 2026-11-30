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
public sealed class EditModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public GroupInput Input { get; set; } = new();
    public ClassGroup Group { get; private set; } = null!;
    public IReadOnlyList<SelectListItem> Teachers { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken token)
    {
        if (!await LoadAsync(id, token)) return NotFound();
        Input = new GroupInput { Name = Group.Name, AcademicYear = Group.AcademicYear, Type = Group.Type, LeadTeacherId = Group.LeadTeacherId, Capacity = Group.Capacity, IsActive = Group.IsActive, Notes = Group.Notes };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken token)
    {
        if (!ModelState.IsValid) { if (!await LoadAsync(id, token)) return NotFound(); return Page(); }
        var group = await db.ClassGroups.SingleOrDefaultAsync(x => x.Id == id, token);
        if (group is null) return NotFound();
        var name = Input.Name.Trim(); var year = Input.AcademicYear.Trim();
        if (await db.ClassGroups.AnyAsync(x => x.Id != id && x.Name == name && x.AcademicYear == year, token))
        {
            ModelState.AddModelError("Input.Name", "A class or group with this name already exists for this academic year.");
            await LoadAsync(id, token); return Page();
        }
        if (Input.LeadTeacherId is Guid teacherId && !await db.StaffMembers.AnyAsync(x => x.Id == teacherId && x.Status == StaffStatus.Active && (x.Role == StaffRole.Teacher || x.Role == StaffRole.SpecialEducator), token))
        {
            ModelState.AddModelError("Input.LeadTeacherId", "Select an active teacher or special educator.");
            await LoadAsync(id, token); return Page();
        }
        group.Name = name; group.AcademicYear = year; group.Type = Input.Type; group.LeadTeacherId = Input.LeadTeacherId;
        group.Capacity = Input.Capacity; group.IsActive = Input.IsActive; group.Notes = string.IsNullOrWhiteSpace(Input.Notes) ? null : Input.Notes.Trim(); group.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(token);
        TempData["SuccessMessage"] = "Class or group updated.";
        return RedirectToPage("Details", new { id });
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken token)
    {
        Group = await db.ClassGroups.AsNoTracking().Include(x => x.LeadTeacher).SingleOrDefaultAsync(x => x.Id == id, token) ?? null!;
        if (Group is null) return false;
        Teachers = await db.StaffMembers.AsNoTracking().Where(x => x.Status == StaffStatus.Active && (x.Role == StaffRole.Teacher || x.Role == StaffRole.SpecialEducator))
            .OrderBy(x => x.FullName).Select(x => new SelectListItem($"{x.FullName} · {x.StaffNumber}", x.Id.ToString())).ToListAsync(token);
        return true;
    }

    public sealed class GroupInput
    {
        [Required, StringLength(120)] public string Name { get; set; } = string.Empty;
        [Required, StringLength(32)] public string AcademicYear { get; set; } = string.Empty;
        public ClassGroupType Type { get; set; }
        public Guid? LeadTeacherId { get; set; }
        [Range(1, 10000)] public int? Capacity { get; set; }
        public bool IsActive { get; set; }
        [StringLength(2000)] public string? Notes { get; set; }
    }
}
