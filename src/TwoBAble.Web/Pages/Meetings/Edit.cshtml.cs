using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Meetings;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Meetings;

[Authorize(Policy = "OfficeStaff")]
public sealed class EditModel(SchoolDbContext db) : PageModel
{
    [BindProperty] public MeetingInput Input { get; set; } = new();
    public OfficialMeeting Meeting { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) return NotFound();
        Input = new MeetingInput
        {
            Title = Meeting.Title, MeetingDate = Meeting.MeetingDate, Location = Meeting.Location,
            Agenda = Meeting.Agenda, Summary = Meeting.Summary,
            Attendees = Meeting.Attendees.OrderBy(x => x.DisplayOrder).Select(x => new AttendeeInput
            {
                FullName = x.FullName, PhoneNumber = x.PhoneNumber, Department = x.Department,
                JobTitle = x.JobTitle, Organization = x.Organization
            }).ToList()
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        if (Input.Attendees.Count == 0) ModelState.AddModelError("Input.Attendees", "Add at least one attendee to the meeting record.");
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id, cancellationToken)) return NotFound();
            if (Input.Attendees.Count == 0) Input.Attendees.Add(new AttendeeInput());
            return Page();
        }

        var meeting = await db.OfficialMeetings.Include(x => x.Attendees)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (meeting is null) return NotFound();
        meeting.Title = Input.Title.Trim();
        meeting.MeetingDate = Input.MeetingDate;
        meeting.Location = Clean(Input.Location);
        meeting.Agenda = Input.Agenda.Trim();
        meeting.Summary = Input.Summary.Trim();
        meeting.UpdatedAtUtc = DateTime.UtcNow;
        db.MeetingAttendees.RemoveRange(meeting.Attendees);
        meeting.Attendees.Clear();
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
        await db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Meeting record updated.";
        return RedirectToPage("Details", new { id });
    }

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        Meeting = await db.OfficialMeetings.AsNoTracking().Include(x => x.Attendees)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken) ?? null!;
        return Meeting is not null;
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
