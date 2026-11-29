namespace TwoBAble.Core.Students;

public sealed class StudentFeeEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public StudentFeeEntryType EntryType { get; set; }
    public DateOnly EntryDate { get; set; }
    public decimal Amount { get; set; }
    public required string Description { get; set; }
    public FeePaymentMethod? PaymentMethod { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? RecordedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Student Student { get; set; } = null!;
}
