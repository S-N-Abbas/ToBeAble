using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class DetailsModel(SchoolDbContext db) : PageModel
{
    public Student Student { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking().Include(record => record.Contacts)
            .SingleOrDefaultAsync(record => record.Id == id, cancellationToken);
        if (student is null) return NotFound();
        Student = student;
        return Page();
    }
}
