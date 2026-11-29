using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class ReceiptModel(SchoolDbContext db) : PageModel
{
    public StudentFeeEntry Entry { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid entryId, CancellationToken cancellationToken)
    {
        var entry = await db.StudentFeeEntries.AsNoTracking().Include(x => x.Student)
            .SingleOrDefaultAsync(x => x.Id == entryId && x.EntryType == StudentFeeEntryType.Payment, cancellationToken);
        if (entry is null) return NotFound();
        Entry = entry;
        return Page();
    }
}
