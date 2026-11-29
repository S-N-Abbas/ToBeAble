using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Operations;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Maintenance;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public IReadOnlyList<MaintenanceWorkOrder> WorkOrders { get; private set; } = [];
    public MaintenanceStatus? Status { get; private set; }
    public string? Search { get; private set; }

    public async Task OnGetAsync(string? search, MaintenanceStatus? status, CancellationToken cancellationToken)
    {
        Search = search?.Trim(); Status = status;
        var query = db.MaintenanceWorkOrders.AsNoTracking().Include(x => x.Expenses).AsQueryable();
        if (Status is not null) query = query.Where(x => x.Status == Status);
        if (!string.IsNullOrWhiteSpace(Search)) query = query.Where(x => EF.Functions.ILike(x.WorkOrderNumber, $"%{Search}%") || EF.Functions.ILike(x.Title, $"%{Search}%") || (x.Location != null && EF.Functions.ILike(x.Location, $"%{Search}%")));
        WorkOrders = await query.OrderByDescending(x => x.ReportedOn).Take(300).ToListAsync(cancellationToken);
    }
}
