namespace TwoBAble.Core.Staff;

public sealed class StaffMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string StaffNumber { get; set; }
    public required string FullName { get; set; }
    public string? PreferredName { get; set; }
    public StaffRole Role { get; set; }
    public string? JobTitle { get; set; }
    public string? PhoneNumber { get; set; }
    public string? EmailAddress { get; set; }
    public string? Address { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public StaffStatus Status { get; set; } = StaffStatus.Active;
    public PayBasis? PayBasis { get; set; }
    public decimal? AgreedPayRate { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public ICollection<WagePayment> WagePayments { get; } = new List<WagePayment>();
}

public sealed class WagePayment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StaffMemberId { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public DateOnly PaidOn { get; set; }
    public decimal Amount { get; set; }
    public WagePaymentMethod Method { get; set; }
    public required string VoucherNumber { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }
    public string? RecordedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public StaffMember StaffMember { get; set; } = null!;
}
