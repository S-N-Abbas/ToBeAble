using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Staff;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Staff;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public IReadOnlyList<StaffMember> Staff { get; private set; } = [];
    public string? Search { get; private set; }
    public StaffStatus? Status { get; private set; }

    public async Task OnGetAsync(string? search, StaffStatus? status, CancellationToken cancellationToken)
    {
        Search = search?.Trim();
        Status = status;
        var query = db.StaffMembers.AsNoTracking();
        if (Status is not null) query = query.Where(x => x.Status == Status);
        if (!string.IsNullOrWhiteSpace(Search))
            query = query.Where(x => EF.Functions.ILike(x.StaffNumber, $"%{Search}%") || EF.Functions.ILike(x.FullName, $"%{Search}%") || (x.JobTitle != null && EF.Functions.ILike(x.JobTitle, $"%{Search}%")));
        Staff = await query.OrderBy(x => x.FullName).Take(250).ToListAsync(cancellationToken);
    }
}
