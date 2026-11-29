using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Staff;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Staff;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public StaffInput Input { get; set; } = new();

    public void OnGet() => Input.StartDate = DateOnly.FromDateTime(DateTime.Today);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Page();
        if (Input.AgreedPayRate is < 0 or > 9999999999.99m) ModelState.AddModelError("Input.AgreedPayRate", "Enter a valid non-negative rate.");
        if (!ModelState.IsValid) return Page();
        var sequence = await db.Database.SqlQueryRaw<long>("SELECT nextval('staff_number_seq') AS \"Value\"").SingleAsync(cancellationToken);
        var member = new StaffMember
        {
            StaffNumber = $"2BA-STF-{DateTime.UtcNow.Year}-{sequence:D5}",
            FullName = Input.FullName.Trim(), PreferredName = Clean(Input.PreferredName), Role = Input.Role,
            JobTitle = Clean(Input.JobTitle), PhoneNumber = Clean(Input.PhoneNumber), EmailAddress = Clean(Input.EmailAddress),
            Address = Clean(Input.Address), StartDate = Input.StartDate, Status = StaffStatus.Active,
            PayBasis = Input.PayBasis, AgreedPayRate = Input.AgreedPayRate,
            Notes = Clean(Input.Notes), CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.StaffMembers.Add(member);
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Staff record created.";
        return RedirectToPage("Details", new { id = member.Id });
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class StaffInput
    {
        [Required, StringLength(160)] public string FullName { get; set; } = string.Empty;
        [StringLength(100)] public string? PreferredName { get; set; }
        public StaffRole Role { get; set; }
        [StringLength(120)] public string? JobTitle { get; set; }
        [Phone, StringLength(40)] public string? PhoneNumber { get; set; }
        [EmailAddress, StringLength(254)] public string? EmailAddress { get; set; }
        [StringLength(1000)] public string? Address { get; set; }
        public DateOnly StartDate { get; set; }
        public PayBasis? PayBasis { get; set; }
        public decimal? AgreedPayRate { get; set; }
        [StringLength(2000)] public string? Notes { get; set; }
    }
}
