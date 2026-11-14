namespace TwoBAble.Core.Students;

public sealed class StudentContact
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }

    public required string FullName { get; set; }

    public required string Relationship { get; set; }

    public required string PhoneNumber { get; set; }

    public string? EmailAddress { get; set; }

    public bool IsPrimaryContact { get; set; }

    public bool IsEmergencyContact { get; set; }

    public Student Student { get; set; } = null!;
}
