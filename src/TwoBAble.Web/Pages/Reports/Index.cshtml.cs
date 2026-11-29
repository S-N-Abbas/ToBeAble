using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Admissions;
using TwoBAble.Core.Operations;
using TwoBAble.Core.Staff;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Reports;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public DateOnly From { get; private set; }
    public DateOnly To { get; private set; }
    public int ActiveStudents { get; private set; }
    public int ActiveStaff { get; private set; }
    public decimal FeesCharged { get; private set; }
    public decimal FeesCollected { get; private set; }
    public decimal CurrentFeeBalance { get; private set; }
    public decimal WagesPaid { get; private set; }
    public decimal ExpensesPaid { get; private set; }
    public IReadOnlyList<StatusSummary> Admissions { get; private set; } = [];
    public IReadOnlyList<ExpenseSummary> ExpensesByCategory { get; private set; } = [];
    public IReadOnlyList<WageSummary> WagesByStaff { get; private set; } = [];
    public IReadOnlyList<FeeBalanceSummary> StudentsWithBalance { get; private set; } = [];
    public IReadOnlyList<MaintenanceWorkOrder> OpenWorkOrders { get; private set; } = [];
    public IReadOnlyList<ProgressReviewSummary> ReviewsDue { get; private set; } = [];
    public int OpenWorkOrderCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        From = from ?? new DateOnly(today.Year, today.Month, 1);
        To = to ?? today;
        if (From > To)
        {
            ModelState.AddModelError(string.Empty, "The start date must be on or before the end date.");
            return Page();
        }

        ActiveStudents = await db.Students.CountAsync(x => x.Status == StudentStatus.Active, cancellationToken);
        ActiveStaff = await db.StaffMembers.CountAsync(x => x.Status == StaffStatus.Active, cancellationToken);

        var feeEntries = db.StudentFeeEntries.AsNoTracking();
        FeesCharged = await feeEntries.Where(x => x.EntryType == StudentFeeEntryType.Charge && x.EntryDate >= From && x.EntryDate <= To)
            .Select(x => (decimal?)x.Amount).SumAsync(cancellationToken) ?? 0m;
        FeesCollected = await feeEntries.Where(x => x.EntryType == StudentFeeEntryType.Payment && x.EntryDate >= From && x.EntryDate <= To)
            .Select(x => (decimal?)x.Amount).SumAsync(cancellationToken) ?? 0m;
        var allCharges = await feeEntries.Where(x => x.EntryType == StudentFeeEntryType.Charge).Select(x => (decimal?)x.Amount).SumAsync(cancellationToken) ?? 0m;
        var allPayments = await feeEntries.Where(x => x.EntryType == StudentFeeEntryType.Payment).Select(x => (decimal?)x.Amount).SumAsync(cancellationToken) ?? 0m;
        CurrentFeeBalance = allCharges - allPayments;

        Admissions = await db.AdmissionApplications.AsNoTracking()
            .Where(x => x.ApplicationDate >= From && x.ApplicationDate <= To)
            .GroupBy(x => x.Status)
            .Select(group => new StatusSummary(group.Key, group.Count()))
            .OrderBy(x => x.Status)
            .ToListAsync(cancellationToken);

        var expenseQuery = db.ExpenseEntries.AsNoTracking().Where(x => x.ExpenseDate >= From && x.ExpenseDate <= To);
        ExpensesPaid = await expenseQuery.Select(x => (decimal?)x.Amount).SumAsync(cancellationToken) ?? 0m;
        ExpensesByCategory = await expenseQuery.GroupBy(x => x.Category)
            .Select(group => new ExpenseSummary(group.Key, group.Count(), group.Sum(x => x.Amount)))
            .OrderByDescending(x => x.Total)
            .ToListAsync(cancellationToken);

        var wageQuery = db.WagePayments.AsNoTracking().Where(x => x.PaidOn >= From && x.PaidOn <= To);
        WagesPaid = await wageQuery.Select(x => (decimal?)x.Amount).SumAsync(cancellationToken) ?? 0m;
        WagesByStaff = await wageQuery.GroupBy(x => new { x.StaffMemberId, x.StaffMember.StaffNumber, x.StaffMember.FullName })
            .Select(group => new WageSummary(group.Key.StaffNumber, group.Key.FullName, group.Count(), group.Sum(x => x.Amount)))
            .OrderByDescending(x => x.Total)
            .Take(50)
            .ToListAsync(cancellationToken);

        var balances = db.StudentFeeEntries.AsNoTracking()
            .GroupBy(x => x.StudentId)
            .Select(group => new
            {
                StudentId = group.Key,
                Charges = group.Sum(x => x.EntryType == StudentFeeEntryType.Charge ? x.Amount : 0m),
                Payments = group.Sum(x => x.EntryType == StudentFeeEntryType.Payment ? x.Amount : 0m)
            });
        StudentsWithBalance = await balances.Join(db.Students.AsNoTracking(), x => x.StudentId, x => x.Id,
                (balance, student) => new { student.Id, student.StudentNumber, student.FullName, Balance = balance.Charges - balance.Payments })
            .Where(x => x.Balance != 0)
            .OrderByDescending(x => x.Balance)
            .Take(50)
            .Select(x => new FeeBalanceSummary(x.Id, x.StudentNumber, x.FullName, x.Balance))
            .ToListAsync(cancellationToken);

        var openOrders = db.MaintenanceWorkOrders.AsNoTracking()
            .Where(x => x.Status != MaintenanceStatus.Completed && x.Status != MaintenanceStatus.Cancelled);
        OpenWorkOrderCount = await openOrders.CountAsync(cancellationToken);
        OpenWorkOrders = await openOrders.OrderByDescending(x => x.Priority).ThenBy(x => x.ReportedOn).Take(50).ToListAsync(cancellationToken);

        ReviewsDue = await db.StudentProgressEntries.AsNoTracking()
            .Where(x => x.ReviewDate != null && x.ReviewDate <= To)
            .OrderBy(x => x.ReviewDate)
            .Take(50)
            .Select(x => new ProgressReviewSummary(x.StudentId, x.Student.StudentNumber, x.Student.FullName, x.Id, x.Goal, x.ReviewDate!.Value))
            .ToListAsync(cancellationToken);

        return Page();
    }

    public sealed record StatusSummary(AdmissionStatus Status, int Count);
    public sealed record ExpenseSummary(ExpenseCategory Category, int Count, decimal Total);
    public sealed record WageSummary(string StaffNumber, string StaffName, int PaymentCount, decimal Total);
    public sealed record FeeBalanceSummary(Guid StudentId, string StudentNumber, string StudentName, decimal Balance);
    public sealed record ProgressReviewSummary(Guid StudentId, string StudentNumber, string StudentName, Guid EntryId, string Goal, DateOnly ReviewDate);
}
