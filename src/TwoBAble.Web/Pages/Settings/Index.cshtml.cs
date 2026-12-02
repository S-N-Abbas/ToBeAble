using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Organization;
using TwoBAble.Data.Persistence;
using TwoBAble.Web.Infrastructure;

namespace TwoBAble.Web.Pages.Settings;

[Authorize(Policy = "AdminOnly")]
public sealed class IndexModel(SchoolDbContext db, SchoolSettingsProvider settingsProvider, IWebHostEnvironment environment) : PageModel
{
    private const long MaxLogoBytes = 2 * 1024 * 1024;
    [BindProperty] public SettingsInput Input { get; set; } = new();
    [BindProperty] public IFormFile? LogoUpload { get; set; }
    public bool HasLogo { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        HasLogo = !string.IsNullOrWhiteSpace(settings.LogoFileName);
        Input = new SettingsInput
        {
            DisplayName = settings.DisplayName,
            FullLegalName = settings.FullLegalName,
            AddressLine1 = settings.AddressLine1,
            AddressLine2 = settings.AddressLine2,
            City = settings.City,
            StateOrProvince = settings.StateOrProvince,
            PostalCode = settings.PostalCode,
            Country = settings.Country,
            PrimaryPhone = settings.PrimaryPhone,
            SecondaryPhone = settings.SecondaryPhone,
            EmailAddress = settings.EmailAddress,
            Website = settings.Website,
            RegistrationNumber = settings.RegistrationNumber
        };
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        (string? ContentType, string? Extension) logoType = (null, null);
        if (LogoUpload is { Length: > 0 })
        {
            if (LogoUpload.Length > MaxLogoBytes)
                ModelState.AddModelError(nameof(LogoUpload), "The logo image must be 2 MB or smaller.");
            else
            {
                logoType = await IdentifyLogoAsync(LogoUpload, cancellationToken);
                if (logoType.ContentType is null)
                    ModelState.AddModelError(nameof(LogoUpload), "Choose a valid PNG or JPEG image.");
            }
        }
        if (!ModelState.IsValid)
        {
            var currentSettings = await settingsProvider.GetAsync(cancellationToken);
            HasLogo = !string.IsNullOrWhiteSpace(currentSettings.LogoFileName);
            return Page();
        }

        var settings = await db.SchoolSettings.SingleOrDefaultAsync(x => x.Id == SchoolSettings.SingletonId, cancellationToken);
        if (settings is null)
        {
            settings = new SchoolSettings();
            db.SchoolSettings.Add(settings);
        }

        settings.DisplayName = Input.DisplayName.Trim();
        settings.FullLegalName = Input.FullLegalName.Trim();
        settings.AddressLine1 = Clean(Input.AddressLine1);
        settings.AddressLine2 = Clean(Input.AddressLine2);
        settings.City = Clean(Input.City);
        settings.StateOrProvince = Clean(Input.StateOrProvince);
        settings.PostalCode = Clean(Input.PostalCode);
        settings.Country = Clean(Input.Country);
        settings.PrimaryPhone = Clean(Input.PrimaryPhone);
        settings.SecondaryPhone = Clean(Input.SecondaryPhone);
        settings.EmailAddress = Clean(Input.EmailAddress);
        settings.Website = Clean(Input.Website);
        settings.RegistrationNumber = Clean(Input.RegistrationNumber);
        var previousLogo = settings.LogoFileName;
        if (logoType.ContentType is not null)
        {
            var directory = Path.Combine(environment.ContentRootPath, "App_Data", "School");
            Directory.CreateDirectory(directory);
            var fileName = $"logo-{Guid.NewGuid():N}{logoType.Extension}";
            var fullPath = Path.Combine(directory, fileName);
            await using (var stream = System.IO.File.Create(fullPath))
                await LogoUpload!.CopyToAsync(stream, cancellationToken);
            settings.LogoFileName = fileName;
            settings.LogoContentType = logoType.ContentType;
        }
        settings.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        settingsProvider.Invalidate();
        DeleteOldLogo(previousLogo, settings.LogoFileName);
        TempData["SuccessMessage"] = "School settings saved.";
        return RedirectToPage();
    }

    private async Task<(string? ContentType, string? Extension)> IdentifyLogoAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header, cancellationToken);
        if (read >= 8 && header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ("image/png", ".png");
        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return ("image/jpeg", ".jpg");
        return (null, null);
    }

    private void DeleteOldLogo(string? oldFileName, string? newFileName)
    {
        if (string.IsNullOrWhiteSpace(oldFileName) || oldFileName == newFileName) return;
        var safeName = Path.GetFileName(oldFileName);
        var path = Path.Combine(environment.ContentRootPath, "App_Data", "School", safeName);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class SettingsInput
    {
        [Required, StringLength(160)] public string DisplayName { get; set; } = "2 B Able";
        [Required, StringLength(200)] public string FullLegalName { get; set; } = "2 B Able";
        [StringLength(180)] public string? AddressLine1 { get; set; }
        [StringLength(180)] public string? AddressLine2 { get; set; }
        [StringLength(100)] public string? City { get; set; }
        [StringLength(100)] public string? StateOrProvince { get; set; }
        [StringLength(24)] public string? PostalCode { get; set; }
        [StringLength(100)] public string? Country { get; set; }
        [Phone, StringLength(40)] public string? PrimaryPhone { get; set; }
        [Phone, StringLength(40)] public string? SecondaryPhone { get; set; }
        [EmailAddress, StringLength(254)] public string? EmailAddress { get; set; }
        [Url, StringLength(200)] public string? Website { get; set; }
        [StringLength(100)] public string? RegistrationNumber { get; set; }
    }
}
