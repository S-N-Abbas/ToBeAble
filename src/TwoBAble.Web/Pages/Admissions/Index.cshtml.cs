using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Admissions;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Admissions;

[Authorize(Policy = "OfficeStaff")]
public sealed class IndexModel(SchoolDbContext db) : PageModel
{
    public IReadOnlyList<AdmissionApplication> Applications { get; private set; } = [];
    public string? Search { get; private set; }
    public AdmissionStatus? Status { get; private set; }

    public async Task OnGetAsync(string? search, AdmissionStatus? status, CancellationToken cancellationToken)
    {
        Search = search?.Trim();
        Status = status;
        var query = db.AdmissionApplications.AsNoTracking().Include(x => x.Student).AsQueryable();
        if (Status is not null) query = query.Where(x => x.Status == Status);
        if (!string.IsNullOrWhiteSpace(Search))
            query = query.Where(x => EF.Functions.ILike(x.ApplicationNumber, $"%{Search}%") || (x.ChildFullName != null && EF.Functions.ILike(x.ChildFullName, $"%{Search}%")));
        Applications = await query.OrderByDescending(x => x.CreatedAtUtc).Take(250).ToListAsync(cancellationToken);
    }
}
