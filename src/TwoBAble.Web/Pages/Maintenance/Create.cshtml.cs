using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Operations;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Maintenance;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public WorkOrderInput Input { get; set; } = new();
    public void OnGet() => Input.ReportedOn = DateOnly.FromDateTime(DateTime.Today);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Page();
        if (Input.ReportedOn == default) ModelState.AddModelError("Input.ReportedOn", "Enter the report date.");
        if (Input.ScheduledFor is not null && Input.ScheduledFor < Input.ReportedOn) ModelState.AddModelError("Input.ScheduledFor", "Scheduled date cannot be before the report date.");
        if (!ModelState.IsValid) return Page();
        var number = await db.Database.SqlQueryRaw<long>("SELECT nextval('maintenance_work_order_number_seq') AS \"Value\"").SingleAsync(cancellationToken);
        var order = new MaintenanceWorkOrder
        {
            WorkOrderNumber = $"2BA-MNT-{DateTime.UtcNow.Year}-{number:D5}", Title = Input.Title.Trim(), Category = Input.Category,
            Description = Input.Description.Trim(), Location = Clean(Input.Location), Priority = Input.Priority,
            Status = MaintenanceStatus.Reported, ReportedOn = Input.ReportedOn, ScheduledFor = Input.ScheduledFor,
            AssignedTo = Clean(Input.AssignedTo), Notes = Clean(Input.Notes), ReportedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.MaintenanceWorkOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = $"Work order {order.WorkOrderNumber} created.";
        return RedirectToPage("Details", new { id = order.Id });
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class WorkOrderInput
    {
        [Required, StringLength(180)] public string Title { get; set; } = string.Empty;
        public MaintenanceCategory Category { get; set; }
        [Required, StringLength(3000)] public string Description { get; set; } = string.Empty;
        [StringLength(160)] public string? Location { get; set; }
        public MaintenancePriority Priority { get; set; } = MaintenancePriority.Normal;
        public DateOnly ReportedOn { get; set; }
        public DateOnly? ScheduledFor { get; set; }
        [StringLength(160)] public string? AssignedTo { get; set; }
        [StringLength(2000)] public string? Notes { get; set; }
    }
}
