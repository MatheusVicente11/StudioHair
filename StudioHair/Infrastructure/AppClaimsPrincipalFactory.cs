using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using StudioHair.Models;

namespace StudioHair.Infrastructure;

/// <summary>
/// Adiciona o nome do usuário às claims do cookie, para exibição na navbar.
/// </summary>
public sealed class AppClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    public const string DisplayNameClaim = "studiohair:display_name";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(DisplayNameClaim, user.Name ?? string.Empty));
        return identity;
    }
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>Primeiro nome do usuário autenticado (ou o e-mail, se o nome não estiver disponível).</summary>
    public static string GetFirstName(this ClaimsPrincipal principal)
    {
        var name = principal.FindFirstValue(AppClaimsPrincipalFactory.DisplayNameClaim);
        if (string.IsNullOrWhiteSpace(name))
        {
            return principal.Identity?.Name ?? "Cliente";
        }

        return name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
    }
}
