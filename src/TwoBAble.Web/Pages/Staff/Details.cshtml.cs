using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Staff;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Staff;

[Authorize(Policy = "OfficeStaff")]
public sealed class DetailsModel(SchoolDbContext db) : PageModel
{
    public StaffMember StaffMember { get; private set; } = null!;
    public decimal TotalWagesPaid => StaffMember.WagePayments.Sum(x => x.Amount);

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var staffMember = await db.StaffMembers.AsNoTracking().Include(x => x.WagePayments)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (staffMember is null) return NotFound();
        StaffMember = staffMember;
        return Page();
    }
}
