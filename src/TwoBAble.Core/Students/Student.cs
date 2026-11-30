using TwoBAble.Core.Admissions;

namespace TwoBAble.Core.Students;

public sealed class Student
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string StudentNumber { get; set; }
    public required string FullName { get; set; }
    public string? PreferredName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateOnly AdmissionDate { get; set; }
    public StudentStatus Status { get; set; } = StudentStatus.Active;
    public ICollection<StudentContact> Contacts { get; } = new List<StudentContact>();
    public ICollection<StudentClassPlacement> ClassPlacements { get; } = new List<StudentClassPlacement>();
    public ICollection<StudentFeeEntry> FeeEntries { get; } = new List<StudentFeeEntry>();
    public ICollection<StudentProgressEntry> ProgressEntries { get; } = new List<StudentProgressEntry>();
    public AdmissionApplication? AdmissionApplication { get; set; }
}
