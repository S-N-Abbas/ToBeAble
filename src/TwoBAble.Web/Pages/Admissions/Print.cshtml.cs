using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Admissions;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Admissions;

[Authorize(Policy = "OfficeStaff")]
public sealed class PrintModel(SchoolDbContext db, IWebHostEnvironment environment) : PageModel
{
    public AdmissionApplication Application { get; private set; } = null!;
    public string? ChildPhotoDataUrl { get; private set; }
    public bool PhotoFileUnavailable { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var application = await db.AdmissionApplications.AsNoTracking()
            .Include(x => x.Student)
            .Include(x => x.Documents)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();
        Application = application;

        var photo = application.Documents.Where(x => x.DocumentType == AdmissionDocumentType.ChildPhotograph)
            .OrderByDescending(x => x.UploadedAtUtc).ThenByDescending(x => x.Id).FirstOrDefault();
        PhotoFileUnavailable = photo is not null;
        if (photo is not null && photo.ContentType is "image/jpeg" or "image/png")
        {
            var folder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "AdmissionDocuments"));
            var photoPath = Path.GetFullPath(Path.Combine(folder, Path.GetFileName(photo.StorageFileName)));
            if (photoPath.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                System.IO.File.Exists(photoPath))
            {
                var bytes = await System.IO.File.ReadAllBytesAsync(photoPath, cancellationToken);
                ChildPhotoDataUrl = $"data:{photo.ContentType};base64,{Convert.ToBase64String(bytes)}";
                PhotoFileUnavailable = false;
            }
        }
        return Page();
    }
}
