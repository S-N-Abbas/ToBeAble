using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Meetings;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Meetings;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public IReadOnlyList<OfficialMeeting> Meetings { get; private set; } = [];
    public string? Search { get; private set; }
    public DateOnly? From { get; private set; }
    public DateOnly? To { get; private set; }

    public async Task OnGetAsync(string? search, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        Search = search?.Trim();
        From = from;
        To = to;
        if (From is not null && To is not null && From > To)
        {
            ModelState.AddModelError(string.Empty, "The start date must be on or before the end date.");
            return;
        }

        var query = db.OfficialMeetings.AsNoTracking().Include(x => x.Attendees).AsQueryable();
        if (From is not null) query = query.Where(x => x.MeetingDate >= From);
        if (To is not null) query = query.Where(x => x.MeetingDate <= To);
        if (!string.IsNullOrWhiteSpace(Search))
            query = query.Where(x => EF.Functions.ILike(x.MeetingNumber, $"%{Search}%") ||
                EF.Functions.ILike(x.Title, $"%{Search}%") ||
                x.Attendees.Any(a => EF.Functions.ILike(a.FullName, $"%{Search}%") ||
                    EF.Functions.ILike(a.Department, $"%{Search}%") || EF.Functions.ILike(a.JobTitle, $"%{Search}%")));
        Meetings = await query.OrderByDescending(x => x.MeetingDate).ThenByDescending(x => x.CreatedAtUtc)
            .Take(250).ToListAsync(cancellationToken);
    }
}
