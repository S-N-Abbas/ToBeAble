using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class DetailsModel(SchoolDbContext db) : PageModel
{
    public Student Student { get; private set; } = null!;
    public decimal TotalCharges => Student.FeeEntries.Where(x => x.EntryType == StudentFeeEntryType.Charge).Sum(x => x.Amount);
    public decimal TotalPayments => Student.FeeEntries.Where(x => x.EntryType == StudentFeeEntryType.Payment).Sum(x => x.Amount);
    public decimal Balance => TotalCharges - TotalPayments;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking()
            .Include(x => x.Contacts)
            .Include(x => x.AdmissionApplication)
            .Include(x => x.FeeEntries)
            .Include(x => x.ProgressEntries)
            .Include(x => x.ClassPlacements).ThenInclude(x => x.ClassGroup)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (student is null) return NotFound();
        Student = student;
        return Page();
    }
}
