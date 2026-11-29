using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students.Progress;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public Student Student { get; private set; } = null!;
    public IReadOnlyList<StudentProgressEntry> Entries { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking()
            .Include(x => x.ProgressEntries)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (student is null) return NotFound();
        Student = student;
        Entries = student.ProgressEntries.OrderByDescending(x => x.RecordedOn).ThenByDescending(x => x.CreatedAtUtc).Take(200).ToList();
        return Page();
    }
}