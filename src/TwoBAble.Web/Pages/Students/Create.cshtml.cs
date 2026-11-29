using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TwoBAble.Web.Pages.Students;

[Authorize(Policy = "OfficeStaff")]
public sealed class CreateModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Admissions/Create");
    public IActionResult OnPost() => RedirectToPage("/Admissions/Create");
}
