using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Staff;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Staff;

[Authorize(Policy = "OfficeStaff")]
public sealed class WageVoucherModel(SchoolDbContext db) : PageModel
{
    public WagePayment Payment { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        var payment = await db.WagePayments.AsNoTracking().Include(x => x.StaffMember)
            .SingleOrDefaultAsync(x => x.Id == paymentId, cancellationToken);
        if (payment is null) return NotFound();
        Payment = payment;
        return Page();
    }
}
