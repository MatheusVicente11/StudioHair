using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StudioHair.Models;

namespace StudioHair.Areas.Identity.Pages.Account;

/// <summary>
/// Logout via POST (com token antiforgery). Um GET exibe a confirmação.
/// </summary>
[AllowAnonymous]
public class LogoutModel(SignInManager<ApplicationUser> signInManager, ILogger<LogoutModel> logger) : PageModel
{
    public IActionResult OnGet()
    {
        if (!signInManager.IsSignedIn(User))
        {
            return RedirectToAction("Index", "Home", new { area = "" });
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        await signInManager.SignOutAsync();
        logger.LogInformation("Usuário saiu do sistema.");
        TempData["Info"] = "Você saiu da sua conta. Até a próxima!";

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home", new { area = "" });
    }
}
