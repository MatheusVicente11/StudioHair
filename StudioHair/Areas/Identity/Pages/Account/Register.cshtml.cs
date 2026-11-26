using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StudioHair.Infrastructure;
using StudioHair.Models;
using StudioHair.Services;

namespace StudioHair.Areas.Identity.Pages.Account;

/// <summary>
/// Cadastro público de clientes. Sempre cria usuários com a role "User" —
/// não existe campo de perfil no formulário, e a role é definida apenas no servidor.
/// </summary>
[AllowAnonymous]
public class RegisterModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ISalonClock clock,
    ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Informe seu nome.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
        [Display(Name = "Nome completo")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe seu e-mail.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        [StringLength(256)]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Informe um telefone válido.")]
        [StringLength(20)]
        [Display(Name = "Telefone / WhatsApp")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Informe uma senha.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter pelo menos {2} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Senha")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirme a senha.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "A confirmação não confere com a senha.")]
        [Display(Name = "Confirmar senha")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public IActionResult OnGet(string? returnUrl = null)
    {
        if (signInManager.IsSignedIn(User))
        {
            return LocalRedirect(Url.Content("~/"));
        }

        ReturnUrl = returnUrl;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            Name = Input.Name.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(Input.PhoneNumber) ? null : Input.PhoneNumber.Trim(),
            RegistrationDate = clock.Now
        };

        var result = await userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                // DuplicateUserName e DuplicateEmail trazem a mesma mensagem; evita exibi-la duas vezes.
                if (error.Code == nameof(IdentityErrorDescriber.DuplicateUserName))
                {
                    continue;
                }

                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        // Cadastro público: exclusivamente a role User.
        var roleResult = await userManager.AddToRoleAsync(user, AppRoles.User);
        if (!roleResult.Succeeded)
        {
            logger.LogError("Falha ao atribuir a role User ao usuário {Email}.", email);
            await userManager.DeleteAsync(user);
            ModelState.AddModelError(string.Empty, "Não foi possível concluir o cadastro. Tente novamente.");
            return Page();
        }

        logger.LogInformation("Novo cliente cadastrado: {Email}.", email);
        await signInManager.SignInAsync(user, isPersistent: false);

        TempData["Success"] = $"Conta criada com sucesso! Boas-vindas ao StudioHair, {user.Name.Split(' ')[0]}.";
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home", new { area = "" });
    }
}
