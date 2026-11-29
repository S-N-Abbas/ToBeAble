using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Operations;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Expenses;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public IReadOnlyList<ExpenseEntry> Entries { get; private set; } = [];
    public DateOnly? From { get; private set; }
    public DateOnly? To { get; private set; }
    public ExpenseCategory? Category { get; private set; }
    public decimal Total { get; private set; }

    public async Task OnGetAsync(DateOnly? from, DateOnly? to, ExpenseCategory? category, CancellationToken cancellationToken)
    {
        From = from; To = to; Category = category;
        var query = db.ExpenseEntries.AsNoTracking().Include(x => x.MaintenanceWorkOrder).AsQueryable();
        if (From is not null) query = query.Where(x => x.ExpenseDate >= From);
        if (To is not null) query = query.Where(x => x.ExpenseDate <= To);
        if (Category is not null) query = query.Where(x => x.Category == Category);
        Total = await query.Select(x => (decimal?)x.Amount).SumAsync(cancellationToken) ?? 0m;
        Entries = await query.OrderByDescending(x => x.ExpenseDate).ThenByDescending(x => x.CreatedAtUtc).Take(500).ToListAsync(cancellationToken);
    }
}
