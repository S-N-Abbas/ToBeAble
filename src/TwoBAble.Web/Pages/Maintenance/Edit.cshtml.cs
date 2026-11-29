using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Operations;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Maintenance;

[Authorize(Policy = "OfficeStaff")]
public sealed class EditModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public WorkOrderInput Input { get; set; } = new();
    public MaintenanceWorkOrder WorkOrder { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) return NotFound();
        Input = new WorkOrderInput { Title = WorkOrder.Title, Category = WorkOrder.Category, Description = WorkOrder.Description, Location = WorkOrder.Location, Priority = WorkOrder.Priority, Status = WorkOrder.Status, ReportedOn = WorkOrder.ReportedOn, ScheduledFor = WorkOrder.ScheduledFor, CompletedOn = WorkOrder.CompletedOn, AssignedTo = WorkOrder.AssignedTo, Notes = WorkOrder.Notes };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        if (Input.ReportedOn == default) ModelState.AddModelError("Input.ReportedOn", "Enter the report date.");
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            return Page();
        }
        if (Input.ScheduledFor is not null && Input.ScheduledFor < Input.ReportedOn) ModelState.AddModelError("Input.ScheduledFor", "Scheduled date cannot be before the report date.");
        if (Input.Status == MaintenanceStatus.Completed && Input.CompletedOn is null) ModelState.AddModelError("Input.CompletedOn", "Enter the completion date when closing a work order.");
        if (Input.CompletedOn is not null && Input.CompletedOn < Input.ReportedOn) ModelState.AddModelError("Input.CompletedOn", "Completion date cannot be before the report date.");
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            return Page();
        }
        var order = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (order is null) return NotFound();
        order.Title = Input.Title.Trim(); order.Category = Input.Category; order.Description = Input.Description.Trim();
        order.Location = Clean(Input.Location); order.Priority = Input.Priority; order.Status = Input.Status;
        order.ReportedOn = Input.ReportedOn; order.ScheduledFor = Input.ScheduledFor; order.CompletedOn = Input.Status == MaintenanceStatus.Completed ? Input.CompletedOn : null;
        order.AssignedTo = Clean(Input.AssignedTo); order.Notes = Clean(Input.Notes); order.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Work order updated.";
        return RedirectToPage("Details", new { id });
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await db.MaintenanceWorkOrders.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (order is null) return false;
        WorkOrder = order;
        return true;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class WorkOrderInput
    {
        [Required, StringLength(180)] public string Title { get; set; } = string.Empty;
        public MaintenanceCategory Category { get; set; }
        [Required, StringLength(3000)] public string Description { get; set; } = string.Empty;
        [StringLength(160)] public string? Location { get; set; }
        public MaintenancePriority Priority { get; set; }
        public MaintenanceStatus Status { get; set; }
        public DateOnly ReportedOn { get; set; }
        public DateOnly? ScheduledFor { get; set; }
        public DateOnly? CompletedOn { get; set; }
        [StringLength(160)] public string? AssignedTo { get; set; }
        [StringLength(2000)] public string? Notes { get; set; }
    }
}
