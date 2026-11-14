using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Students;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel(SchoolDbContext db) : PageModel
{
    [BindProperty]
    public AdmissionInput Input { get; set; } = new();

    public void OnGet()
    {
        Input.AdmissionDate = DateOnly.FromDateTime(DateTime.Today);
        Input.ContactIsPrimary = true;
        Input.ContactIsEmergency = true;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Page();
        var studentNumber = Input.StudentNumber.Trim();
        if (await db.Students.AnyAsync(student => student.StudentNumber == studentNumber, cancellationToken))
        {
            ModelState.AddModelError("Input.StudentNumber", "That student number is already in use.");
            return Page();
        }
        var student = new Student
        {
            StudentNumber = studentNumber,
            FullName = Input.FullName.Trim(),
            PreferredName = NullIfEmpty(Input.PreferredName),
            DateOfBirth = Input.DateOfBirth,
            AdmissionDate = Input.AdmissionDate,
            Status = StudentStatus.Active
        };
        student.Contacts.Add(new StudentContact
        {
            FullName = Input.ContactFullName.Trim(),
            Relationship = Input.ContactRelationship.Trim(),
            PhoneNumber = Input.ContactPhoneNumber.Trim(),
            EmailAddress = NullIfEmpty(Input.ContactEmailAddress),
            IsPrimaryContact = Input.ContactIsPrimary,
            IsEmergencyContact = Input.ContactIsEmergency
        });
        db.Students.Add(student);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("Input.StudentNumber", "The student number could not be saved. Check that it is unique, then try again.");
            return Page();
        }
        TempData["SuccessMessage"] = $"Admission for {student.FullName} was saved.";
        return RedirectToPage("Details", new { id = student.Id });
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class AdmissionInput
    {
        [Required, StringLength(32), Display(Name = "Student number")]
        public string StudentNumber { get; set; } = string.Empty;
        [Required, StringLength(160), Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;
        [StringLength(100), Display(Name = "Preferred name")]
        public string? PreferredName { get; set; }
        [DataType(DataType.Date), Display(Name = "Date of birth")]
        public DateOnly? DateOfBirth { get; set; }
        [Required, DataType(DataType.Date), Display(Name = "Admission date")]
        public DateOnly AdmissionDate { get; set; }
        [Required, StringLength(160), Display(Name = "Parent or guardian name")]
        public string ContactFullName { get; set; } = string.Empty;
        [Required, StringLength(80), Display(Name = "Relationship to student")]
        public string ContactRelationship { get; set; } = string.Empty;
        [Required, StringLength(40), Phone, Display(Name = "Phone number")]
        public string ContactPhoneNumber { get; set; } = string.Empty;
        [StringLength(254), EmailAddress, Display(Name = "Email address")]
        public string? ContactEmailAddress { get; set; }
        [Display(Name = "Primary contact")]
        public bool ContactIsPrimary { get; set; }
        [Display(Name = "Emergency contact")]
        public bool ContactIsEmergency { get; set; }
    }
}
