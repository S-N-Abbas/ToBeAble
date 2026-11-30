using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.ClassGroups;

[Authorize(Policy = "OfficeStaff")]
public sealed class DetailsModel(SchoolDbContext db) : PageModel
{
    public ClassGroup Group { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken token)
    {
        var group = await db.ClassGroups.AsNoTracking().Include(x => x.LeadTeacher)
            .Include(x => x.StudentPlacements.Where(p => p.EndDate == null)).ThenInclude(x => x.Student)
            .SingleOrDefaultAsync(x => x.Id == id, token);
        if (group is null) return NotFound();
        Group = group;
        return Page();
    }
}
