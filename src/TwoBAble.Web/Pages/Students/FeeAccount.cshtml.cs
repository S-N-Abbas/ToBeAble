using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class FeeAccountModel(SchoolDbContext db) : PageModel
{
    public Student Student { get; private set; } = null!;
    public IReadOnlyList<StudentFeeEntry> Entries { get; private set; } = [];
    public decimal TotalCharges => Entries.Where(x => x.EntryType == StudentFeeEntryType.Charge).Sum(x => x.Amount);
    public decimal TotalPayments => Entries.Where(x => x.EntryType == StudentFeeEntryType.Payment).Sum(x => x.Amount);
    public decimal Balance => TotalCharges - TotalPayments;

    [BindProperty] public ChargeForm Charge { get; set; } = new();
    [BindProperty] public PaymentForm Payment { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        Charge.EntryDate = Payment.EntryDate = DateOnly.FromDateTime(DateTime.Today);
        Payment.Method = FeePaymentMethod.Cash;
        return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostChargeAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return await LoadAndRenderAsync(id, cancellationToken);
        if (Charge.Amount is null or <= 0 or > 9999999999.99m) ModelState.AddModelError("Charge.Amount", "Enter an amount greater than zero and within the supported amount limit.");
        if (Charge.EntryDate is null) ModelState.AddModelError("Charge.EntryDate", "Enter the charge date.");
        if (string.IsNullOrWhiteSpace(Charge.Description)) ModelState.AddModelError("Charge.Description", "Enter a description for this charge.");
        if (Charge.Description?.Length > 300) ModelState.AddModelError("Charge.Description", "Description must be 300 characters or fewer.");
        if (Charge.ReferenceNumber?.Length > 100) ModelState.AddModelError("Charge.ReferenceNumber", "Reference must be 100 characters or fewer.");
        if (!ModelState.IsValid) return await LoadAndRenderAsync(id, cancellationToken);
        if (!await db.Students.AnyAsync(x => x.Id == id, cancellationToken)) return NotFound();

        db.StudentFeeEntries.Add(new StudentFeeEntry
        {
            StudentId = id, EntryType = StudentFeeEntryType.Charge, EntryDate = Charge.EntryDate!.Value,
            Amount = Charge.Amount!.Value, Description = Charge.Description!.Trim(), ReferenceNumber = Clean(Charge.ReferenceNumber),
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier), CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Fee charge posted to the student account.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostPaymentAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return await LoadAndRenderAsync(id, cancellationToken);
        if (Payment.Amount is null or <= 0 or > 9999999999.99m) ModelState.AddModelError("Payment.Amount", "Enter a payment amount greater than zero and within the supported amount limit.");
        if (Payment.EntryDate is null) ModelState.AddModelError("Payment.EntryDate", "Enter the payment date.");
        if (Payment.Method is null) ModelState.AddModelError("Payment.Method", "Choose a payment method.");
        if (Payment.Description?.Length > 300) ModelState.AddModelError("Payment.Description", "Description must be 300 characters or fewer.");
        if (Payment.ReferenceNumber?.Length > 100) ModelState.AddModelError("Payment.ReferenceNumber", "Reference must be 100 characters or fewer.");
        if (!ModelState.IsValid) return await LoadAndRenderAsync(id, cancellationToken);
        if (!await db.Students.AnyAsync(x => x.Id == id, cancellationToken)) return NotFound();

        var receiptSequence = await db.Database.SqlQueryRaw<long>("SELECT nextval('fee_receipt_number_seq') AS \"Value\"").SingleAsync(cancellationToken);
        var receiptNumber = $"2BA-RCP-{DateTime.UtcNow.Year}-{receiptSequence:D6}";
        db.StudentFeeEntries.Add(new StudentFeeEntry
        {
            StudentId = id, EntryType = StudentFeeEntryType.Payment, EntryDate = Payment.EntryDate!.Value,
            Amount = Payment.Amount!.Value, Description = string.IsNullOrWhiteSpace(Payment.Description) ? "Fee payment" : Payment.Description.Trim(),
            PaymentMethod = Payment.Method, ReceiptNumber = receiptNumber, ReferenceNumber = Clean(Payment.ReferenceNumber),
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier), CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = $"Payment recorded. Receipt {receiptNumber} was generated.";
        return RedirectToPage(new { id });
    }

    private async Task<IActionResult> LoadAndRenderAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) return NotFound();
        return Page();
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking().Include(x => x.FeeEntries)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (student is null) return false;
        Student = student;
        Entries = student.FeeEntries.OrderByDescending(x => x.EntryDate).ThenByDescending(x => x.CreatedAtUtc).ToList();
        return true;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class ChargeForm
    {
        public decimal? Amount { get; set; }
        public DateOnly? EntryDate { get; set; }
        public string? Description { get; set; }
        public string? ReferenceNumber { get; set; }
    }

    public sealed class PaymentForm
    {
        public decimal? Amount { get; set; }
        public DateOnly? EntryDate { get; set; }
        public string? Description { get; set; }
        public FeePaymentMethod? Method { get; set; }
        public string? ReferenceNumber { get; set; }
    }
}
