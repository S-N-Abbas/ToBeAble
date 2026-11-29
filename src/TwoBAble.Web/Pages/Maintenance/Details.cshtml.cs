using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Operations;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Maintenance;

[Authorize(Policy = "OfficeStaff")]
public sealed class DetailsModel(SchoolDbContext db) : PageModel
{
    public MaintenanceWorkOrder WorkOrder { get; private set; } = null!;
    public decimal TotalCost => WorkOrder.Expenses.Sum(x => x.Amount);

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await db.MaintenanceWorkOrders.AsNoTracking().Include(x => x.Expenses)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (order is null) return NotFound();
        WorkOrder = order;
        return Page();
    }
}
