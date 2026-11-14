using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public IReadOnlyList<Student> Students { get; private set; } = [];
    public string? Search { get; private set; }

    public async Task OnGetAsync(string? search, CancellationToken cancellationToken)
    {
        Search = search?.Trim();
        var query = db.Students.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            query = query.Where(student =>
                EF.Functions.ILike(student.StudentNumber, $"%{Search}%") ||
                EF.Functions.ILike(student.FullName, $"%{Search}%") ||
                (student.PreferredName != null && EF.Functions.ILike(student.PreferredName, $"%{Search}%")));
        }
        Students = await query.OrderBy(student => student.FullName).Take(200).ToListAsync(cancellationToken);
    }
}
