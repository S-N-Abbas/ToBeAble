using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Staff;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Staff;

[Authorize(Policy = "OfficeStaff")]
public sealed class EditModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public StaffInput Input { get; set; } = new();
    public StaffMember StaffMember { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) return NotFound();
        CopyToInput();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            return Page();
        }
        if (Input.AgreedPayRate is < 0 or > 9999999999.99m) ModelState.AddModelError("Input.AgreedPayRate", "Enter a valid non-negative rate.");
        if (Input.EndDate is not null && Input.EndDate < Input.StartDate) ModelState.AddModelError("Input.EndDate", "End date cannot be before the start date.");
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            return Page();
        }
        var member = await db.StaffMembers.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (member is null) return NotFound();
        member.FullName = Input.FullName.Trim(); member.PreferredName = Clean(Input.PreferredName); member.Role = Input.Role;
        member.JobTitle = Clean(Input.JobTitle); member.PhoneNumber = Clean(Input.PhoneNumber); member.EmailAddress = Clean(Input.EmailAddress);
        member.Address = Clean(Input.Address); member.StartDate = Input.StartDate; member.EndDate = Input.EndDate;
        member.Status = Input.Status; member.PayBasis = Input.PayBasis; member.AgreedPayRate = Input.AgreedPayRate;
        member.Notes = Clean(Input.Notes); member.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Staff record updated.";
        return RedirectToPage("Details", new { id });
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var member = await db.StaffMembers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (member is null) return false;
        StaffMember = member;
        return true;
    }

    private void CopyToInput() => Input = new StaffInput
    {
        FullName = StaffMember.FullName, PreferredName = StaffMember.PreferredName, Role = StaffMember.Role,
        JobTitle = StaffMember.JobTitle, PhoneNumber = StaffMember.PhoneNumber, EmailAddress = StaffMember.EmailAddress,
        Address = StaffMember.Address, StartDate = StaffMember.StartDate, EndDate = StaffMember.EndDate,
        Status = StaffMember.Status, PayBasis = StaffMember.PayBasis, AgreedPayRate = StaffMember.AgreedPayRate, Notes = StaffMember.Notes
    };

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
        public DateOnly? EndDate { get; set; }
        public StaffStatus Status { get; set; }
        public PayBasis? PayBasis { get; set; }
        public decimal? AgreedPayRate { get; set; }
        [StringLength(2000)] public string? Notes { get; set; }
    }
}
