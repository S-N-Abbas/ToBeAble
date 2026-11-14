using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TwoBAble.Web.Areas.Identity.Pages.Account;

[Authorize]
public sealed class LogoutModel(SignInManager<TwoBAble.Data.Identity.ApplicationUser> signInManager) : PageModel
{
    public async Task<IActionResult> OnPostAsync()
    {
        await signInManager.SignOutAsync();
        return RedirectToPage("/Index", new { area = "" });
    }
}
