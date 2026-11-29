namespace TwoBAble.Core.Operations;

public sealed class MaintenanceWorkOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string WorkOrderNumber { get; set; }
    public required string Title { get; set; }
    public MaintenanceCategory Category { get; set; }
    public required string Description { get; set; }
    public string? Location { get; set; }
    public MaintenancePriority Priority { get; set; } = MaintenancePriority.Normal;
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Reported;
    public DateOnly ReportedOn { get; set; }
    public DateOnly? ScheduledFor { get; set; }
    public DateOnly? CompletedOn { get; set; }
    public string? AssignedTo { get; set; }
    public string? Notes { get; set; }
    public string? ReportedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public ICollection<ExpenseEntry> Expenses { get; } = new List<ExpenseEntry>();
}

public sealed class ExpenseEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string ExpenseNumber { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public ExpenseCategory Category { get; set; }
    public required string Payee { get; set; }
    public required string Description { get; set; }
    public decimal Amount { get; set; }
    public ExpensePaymentMethod PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
    public Guid? MaintenanceWorkOrderId { get; set; }
    public MaintenanceWorkOrder? MaintenanceWorkOrder { get; set; }
    public string? RecordedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
