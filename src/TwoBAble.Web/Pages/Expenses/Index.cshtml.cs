using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Operations;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Expenses;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db, IWebHostEnvironment environment) : PageModel
{
    public IReadOnlyList<ExpenseEntry> Entries { get; private set; } = [];
    public DateOnly? From { get; private set; }
    public DateOnly? To { get; private set; }
    public ExpenseCategory? Category { get; private set; }
    public decimal Total { get; private set; }

    public async Task OnGetAsync(DateOnly? from, DateOnly? to, ExpenseCategory? category, CancellationToken cancellationToken)
    {
        From = from; To = to; Category = category;
        var query = db.ExpenseEntries.AsNoTracking().Include(x => x.MaintenanceWorkOrder).Include(x => x.Attachments).AsQueryable();
        if (From is not null) query = query.Where(x => x.ExpenseDate >= From);
        if (To is not null) query = query.Where(x => x.ExpenseDate <= To);
        if (Category is not null) query = query.Where(x => x.Category == Category);
        Total = await query.Select(x => (decimal?)x.Amount).SumAsync(cancellationToken) ?? 0m;
        Entries = await query.OrderByDescending(x => x.ExpenseDate).ThenByDescending(x => x.CreatedAtUtc).Take(500).ToListAsync(cancellationToken);
    }

    public async Task<IActionResult> OnGetAttachmentAsync(Guid id, CancellationToken cancellationToken)
    {
        var attachment = await db.ExpenseAttachments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (attachment is null) return NotFound();
        var folder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "ExpenseDocuments"));
        var fileName = Path.GetFileName(attachment.StorageFileName);
        var filePath = Path.GetFullPath(Path.Combine(folder, fileName));
        if (!filePath.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(filePath))
            return NotFound();
        return new PhysicalFileResult(filePath, attachment.ContentType)
        {
            FileDownloadName = attachment.OriginalFileName,
            EnableRangeProcessing = true
        };
    }
}
