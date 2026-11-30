using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.ClassGroups;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public IReadOnlyList<ClassGroup> Groups { get; private set; } = [];
    public string? Search { get; private set; }
    public string? AcademicYear { get; private set; }

    public async Task OnGetAsync(string? search, string? academicYear, CancellationToken cancellationToken)
    {
        Search = search?.Trim();
        AcademicYear = string.IsNullOrWhiteSpace(academicYear) ? null : academicYear.Trim();
        var query = db.ClassGroups.AsNoTracking().Include(x => x.LeadTeacher)
            .Include(x => x.StudentPlacements.Where(p => p.EndDate == null)).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
            query = query.Where(x => EF.Functions.ILike(x.Name, $"%{Search}%") || EF.Functions.ILike(x.AcademicYear, $"%{Search}%"));
        if (AcademicYear is not null) query = query.Where(x => x.AcademicYear == AcademicYear);
        Groups = await query.OrderByDescending(x => x.AcademicYear).ThenBy(x => x.Name).Take(250).ToListAsync(cancellationToken);
    }
}
