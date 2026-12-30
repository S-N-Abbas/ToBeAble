using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TwoBAble.Web.Pages.Admissions;

[Authorize(Policy = "OfficeStaff")]
public sealed class BlankPrintModel : PageModel { }
