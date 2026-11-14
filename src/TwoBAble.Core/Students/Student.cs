namespace TwoBAble.Core.Students;

public sealed class Student
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required string StudentNumber { get; set; }

    public required string FullName { get; set; }

    public string? PreferredName { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public DateOnly AdmissionDate { get; set; }

    public StudentStatus Status { get; set; } = StudentStatus.Applicant;

    public ICollection<StudentContact> Contacts { get; } = new List<StudentContact>();
}
