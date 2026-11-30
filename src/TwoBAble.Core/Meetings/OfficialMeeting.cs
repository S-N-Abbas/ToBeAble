namespace TwoBAble.Core.Meetings;

public sealed class OfficialMeeting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string MeetingNumber { get; set; }
    public required string Title { get; set; }
    public DateOnly MeetingDate { get; set; }
    public string? Location { get; set; }
    public required string Agenda { get; set; }
    public required string Summary { get; set; }
    public string? RecordedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public ICollection<MeetingAttendee> Attendees { get; } = new List<MeetingAttendee>();
}

public sealed class MeetingAttendee
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OfficialMeetingId { get; set; }
    public required string FullName { get; set; }
    public required string PhoneNumber { get; set; }
    public required string Department { get; set; }
    public required string JobTitle { get; set; }
    public string? Organization { get; set; }
    public int DisplayOrder { get; set; }
    public OfficialMeeting OfficialMeeting { get; set; } = null!;
}
