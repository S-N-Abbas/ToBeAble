using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Meetings;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Meetings;

[Authorize(Policy = "OfficeStaff")]
public sealed class DetailsModel(SchoolDbContext db) : PageModel
{
    public OfficialMeeting Meeting { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var meeting = await db.OfficialMeetings.AsNoTracking().Include(x => x.Attendees)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (meeting is null) return NotFound();
        Meeting = meeting;
        return Page();
    }
}
