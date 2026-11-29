using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Operations;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Expenses;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public ExpenseInput Input { get; set; } = new();
    public IReadOnlyList<MaintenanceWorkOrder> WorkOrders { get; private set; } = [];

    public async Task OnGetAsync(Guid? workOrderId, CancellationToken cancellationToken)
    {
        Input.ExpenseDate = DateOnly.FromDateTime(DateTime.Today);
        Input.Category = ExpenseCategory.RepairsAndMaintenance;
        Input.PaymentMethod = ExpensePaymentMethod.Cash;
        Input.MaintenanceWorkOrderId = workOrderId;
        await LoadWorkOrdersAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (Input.Amount is null or <= 0 or > 9999999999.99m) ModelState.AddModelError("Input.Amount", "Enter an amount greater than zero and within the supported limit.");
        if (Input.ExpenseDate is null) ModelState.AddModelError("Input.ExpenseDate", "Enter the expense date.");
        if (!ModelState.IsValid)
        {
            await LoadWorkOrdersAsync(cancellationToken);
            return Page();
        }
        if (Input.MaintenanceWorkOrderId is not null && !await db.MaintenanceWorkOrders.AnyAsync(x => x.Id == Input.MaintenanceWorkOrderId, cancellationToken))
            ModelState.AddModelError("Input.MaintenanceWorkOrderId", "Choose a valid maintenance work order.");
        if (!ModelState.IsValid)
        {
            await LoadWorkOrdersAsync(cancellationToken);
            return Page();
        }
        var next = await db.Database.SqlQueryRaw<long>("SELECT nextval('expense_number_seq') AS \"Value\"").SingleAsync(cancellationToken);
        var entry = new ExpenseEntry
        {
            ExpenseNumber = $"2BA-EXP-{DateTime.UtcNow.Year}-{next:D6}", ExpenseDate = Input.ExpenseDate!.Value,
            Category = Input.Category, Payee = Input.Payee.Trim(), Description = Input.Description.Trim(), Amount = Input.Amount!.Value,
            PaymentMethod = Input.PaymentMethod, ReferenceNumber = Clean(Input.ReferenceNumber),
            MaintenanceWorkOrderId = Input.MaintenanceWorkOrderId,
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier), CreatedAtUtc = DateTime.UtcNow
        };
        db.ExpenseEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = $"Expense {entry.ExpenseNumber} recorded.";
        return entry.MaintenanceWorkOrderId is Guid workOrderId
            ? RedirectToPage("/Maintenance/Details", new { id = workOrderId })
            : RedirectToPage("Index");
    }

    private async Task LoadWorkOrdersAsync(CancellationToken cancellationToken) =>
        WorkOrders = await db.MaintenanceWorkOrders.AsNoTracking()
            .Where(x => x.Status != MaintenanceStatus.Cancelled)
            .OrderByDescending(x => x.ReportedOn).Take(250).ToListAsync(cancellationToken);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class ExpenseInput
    {
        public DateOnly? ExpenseDate { get; set; }
        public ExpenseCategory Category { get; set; }
        [Required, StringLength(160)] public string Payee { get; set; } = string.Empty;
        [Required, StringLength(500)] public string Description { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
        public ExpensePaymentMethod PaymentMethod { get; set; }
        [StringLength(100)] public string? ReferenceNumber { get; set; }
        public Guid? MaintenanceWorkOrderId { get; set; }
    }
}
