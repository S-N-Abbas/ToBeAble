using System.ComponentModel.DataAnnotations;
using TwoBAble.Core.Staff;

namespace TwoBAble.Core.Students;

public enum ClassGroupType
{
    [Display(Name = "Grade / Class")] GradeClass,
    [Display(Name = "Learning Group")] LearningGroup,
    [Display(Name = "Therapy Group")] TherapyGroup,
    Other
}

public sealed class ClassGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string AcademicYear { get; set; }
    public ClassGroupType Type { get; set; }
    public Guid? LeadTeacherId { get; set; }
    public int? Capacity { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public StaffMember? LeadTeacher { get; set; }
    public ICollection<StudentClassPlacement> StudentPlacements { get; } = new List<StudentClassPlacement>();
}

public sealed class StudentClassPlacement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public Guid ClassGroupId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Notes { get; set; }
    public Student Student { get; set; } = null!;
    public ClassGroup ClassGroup { get; set; } = null!;
}
