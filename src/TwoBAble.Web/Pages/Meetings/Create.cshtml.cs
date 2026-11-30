using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Meetings;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Meetings;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public MeetingInput Input { get; set; } = new();

    public void OnGet()
    {
        Input.MeetingDate = DateOnly.FromDateTime(DateTime.Today);
        Input.Attendees = [new AttendeeInput()];
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (Input.Attendees.Count == 0)
            ModelState.AddModelError("Input.Attendees", "Add at least one attendee to the meeting record.");
        if (!ModelState.IsValid)
        {
            if (Input.Attendees.Count == 0) Input.Attendees.Add(new AttendeeInput());
            return Page();
        }

        var sequence = await db.Database.SqlQueryRaw<long>("SELECT nextval('meeting_record_number_seq') AS \"Value\"")
            .SingleAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var meeting = new OfficialMeeting
        {
            MeetingNumber = $"2BA-MTG-{Input.MeetingDate.Year}-{sequence:D5}",
            Title = Input.Title.Trim(), MeetingDate = Input.MeetingDate, Location = Clean(Input.Location),
            Agenda = Input.Agenda.Trim(), Summary = Input.Summary.Trim(),
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier), CreatedAtUtc = now, UpdatedAtUtc = now
        };
        AddAttendees(meeting);
        db.OfficialMeetings.Add(meeting);
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Official meeting recorded.";
        return RedirectToPage("Details", new { id = meeting.Id });
    }

    private void AddAttendees(OfficialMeeting meeting)
    {
        for (var index = 0; index < Input.Attendees.Count; index++)
        {
            var attendee = Input.Attendees[index];
            meeting.Attendees.Add(new MeetingAttendee
            {
                FullName = attendee.FullName.Trim(), PhoneNumber = attendee.PhoneNumber.Trim(),
                Department = attendee.Department.Trim(), JobTitle = attendee.JobTitle.Trim(),
                Organization = Clean(attendee.Organization), DisplayOrder = index
            });
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class MeetingInput
    {
        [Required, StringLength(200)] public string Title { get; set; } = string.Empty;
        [DataType(DataType.Date)] public DateOnly MeetingDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
        [StringLength(160)] public string? Location { get; set; }
        [Required, StringLength(6000)] public string Agenda { get; set; } = string.Empty;
        [Required, StringLength(10000)] public string Summary { get; set; } = string.Empty;
        public List<AttendeeInput> Attendees { get; set; } = [new()];
    }

    public sealed class AttendeeInput
    {
        [Required, StringLength(160)] public string FullName { get; set; } = string.Empty;
        [Required, Phone, StringLength(40)] public string PhoneNumber { get; set; } = string.Empty;
        [Required, StringLength(120)] public string Department { get; set; } = string.Empty;
        [Required, StringLength(120)] public string JobTitle { get; set; } = string.Empty;
        [StringLength(160)] public string? Organization { get; set; }
    }
}
