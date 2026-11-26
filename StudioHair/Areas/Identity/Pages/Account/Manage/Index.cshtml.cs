using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudioHair.Data;
using StudioHair.Models;
using StudioHair.Services;

namespace StudioHair.Areas.Identity.Pages.Account.Manage;

/// <summary>
/// "Minha conta": dados do perfil do usuário autenticado.
/// </summary>
[Authorize]
public class IndexModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext db,
    ISalonClock clock) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string Email { get; private set; } = string.Empty;

    public DateTime RegistrationDate { get; private set; }

    public bool IsAdmin { get; private set; }

    public int TotalAppointments { get; private set; }

    public int UpcomingAppointments { get; private set; }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Informe seu nome.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
        [Display(Name = "Nome completo")]
        public string Name { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Informe um telefone válido.")]
        [StringLength(20)]
        [Display(Name = "Telefone / WhatsApp")]
        public string? PhoneNumber { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        await LoadAsync(user);
        Input = new InputModel { Name = user.Name, PhoneNumber = user.PhoneNumber };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(user);
            return Page();
        }

        user.Name = Input.Name.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(Input.PhoneNumber) ? null : Input.PhoneNumber.Trim();

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            await LoadAsync(user);
            return Page();
        }

        // Atualiza o cookie para refletir o novo nome na navbar.
        await signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Seus dados foram atualizados com sucesso.";
        return RedirectToPage();
    }

    private async Task LoadAsync(ApplicationUser user)
    {
        var now = clock.Now;
        Email = user.Email ?? string.Empty;
        RegistrationDate = user.RegistrationDate;
        IsAdmin = await userManager.IsInRoleAsync(user, StudioHair.Infrastructure.AppRoles.Admin);
        TotalAppointments = await db.Appointments.CountAsync(a => a.UserId == user.Id);
        UpcomingAppointments = await db.Appointments.CountAsync(a =>
            a.UserId == user.Id &&
            a.AppointmentDate >= now &&
            (a.Status == AppointmentStatus.Pendente || a.Status == AppointmentStatus.Confirmado));
    }
}
