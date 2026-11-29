namespace TwoBAble.Core.Students;

public sealed class StudentProgressEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public DateOnly RecordedOn { get; set; }
    public ProgressDomain Domain { get; set; }
    public required string Goal { get; set; }
    public required string Observation { get; set; }
    public string? SupportsTried { get; set; }
    public ProgressOutcome Outcome { get; set; }
    public string? NextSteps { get; set; }
    public DateOnly? ReviewDate { get; set; }
    public string? RecordedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Student Student { get; set; } = null!;
}