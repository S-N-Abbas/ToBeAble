using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Admissions;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Admissions;

[Authorize(Policy = "OfficeStaff")]
public sealed class PrintModel(SchoolDbContext db) : PageModel
{
    public AdmissionApplication Application { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var application = await db.AdmissionApplications.AsNoTracking()
            .Include(x => x.Student)
            .Include(x => x.Documents)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();
        Application = application;
        return Page();
    }
}
