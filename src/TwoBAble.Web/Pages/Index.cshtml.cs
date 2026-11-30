using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TwoBAble.Web.Pages;

[Authorize(Policy = "OfficeStaff")]
public class IndexModel : PageModel
{
    public void OnGet()
    {

    }
}
