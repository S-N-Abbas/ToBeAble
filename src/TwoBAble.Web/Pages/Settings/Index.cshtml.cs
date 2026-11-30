using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Organization;
using TwoBAble.Data.Persistence;
using TwoBAble.Web.Infrastructure;

namespace TwoBAble.Web.Pages.Settings;

[Authorize(Policy = "AdminOnly")]
public sealed class IndexModel(SchoolDbContext db, SchoolSettingsProvider settingsProvider) : PageModel
{
    [BindProperty] public SettingsInput Input { get; set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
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
        if (!ModelState.IsValid) return Page();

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
        settings.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        settingsProvider.Invalidate();
        TempData["SuccessMessage"] = "School settings saved.";
        return RedirectToPage();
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
