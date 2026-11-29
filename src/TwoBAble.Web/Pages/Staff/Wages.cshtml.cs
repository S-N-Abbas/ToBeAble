using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Staff;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Staff;

[Authorize(Policy = "OfficeStaff")]
public sealed class WagesModel(SchoolDbContext db) : PageModel
{
    public StaffMember StaffMember { get; private set; } = null!;
    public IReadOnlyList<WagePayment> Payments { get; private set; } = [];
    public decimal TotalPaid => Payments.Sum(x => x.Amount);
    [BindProperty] public WageInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        Input.PaidOn = DateOnly.FromDateTime(DateTime.Today);
        Input.PeriodStart = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        Input.PeriodEnd = Input.PeriodStart.Value.AddMonths(1).AddDays(-1);
        Input.Method = WagePaymentMethod.Cash;
        return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            return Page();
        }
        if (Input.Amount is null or <= 0 or > 9999999999.99m) ModelState.AddModelError("Input.Amount", "Enter an amount greater than zero and within the supported limit.");
        if (Input.PeriodStart is null || Input.PeriodEnd is null) ModelState.AddModelError("Input.PeriodStart", "Enter the wage period start and end dates.");
        else if (Input.PeriodEnd < Input.PeriodStart) ModelState.AddModelError("Input.PeriodEnd", "Period end cannot be earlier than its start.");
        if (Input.PaidOn is null) ModelState.AddModelError("Input.PaidOn", "Enter the payment date.");
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            return Page();
        }
        if (!await db.StaffMembers.AnyAsync(x => x.Id == id, cancellationToken)) return NotFound();
        var next = await db.Database.SqlQueryRaw<long>("SELECT nextval('wage_voucher_number_seq') AS \"Value\"").SingleAsync(cancellationToken);
        var voucher = $"2BA-WV-{DateTime.UtcNow.Year}-{next:D6}";
        db.WagePayments.Add(new WagePayment
        {
            StaffMemberId = id, PeriodStart = Input.PeriodStart!.Value, PeriodEnd = Input.PeriodEnd!.Value,
            PaidOn = Input.PaidOn!.Value, Amount = Input.Amount!.Value, Method = Input.Method,
            VoucherNumber = voucher, ReferenceNumber = Clean(Input.ReferenceNumber), Description = Clean(Input.Description),
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier), CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = $"Wage payment recorded. Voucher {voucher} was generated.";
        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var member = await db.StaffMembers.AsNoTracking().Include(x => x.WagePayments).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (member is null) return false;
        StaffMember = member;
        Payments = member.WagePayments.OrderByDescending(x => x.PaidOn).ThenByDescending(x => x.CreatedAtUtc).Take(250).ToList();
        return true;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class WageInput
    {
        public DateOnly? PeriodStart { get; set; }
        public DateOnly? PeriodEnd { get; set; }
        public DateOnly? PaidOn { get; set; }
        public decimal? Amount { get; set; }
        public WagePaymentMethod Method { get; set; }
        [StringLength(100)] public string? ReferenceNumber { get; set; }
        [StringLength(300)] public string? Description { get; set; }
    }
}

