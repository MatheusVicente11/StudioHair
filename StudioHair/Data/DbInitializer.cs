using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StudioHair.Configuration;
using StudioHair.Infrastructure;
using StudioHair.Models;
using StudioHair.Services;

namespace StudioHair.Data;

/// <summary>
/// Inicialização do banco: aplica migrations, cria as roles, o administrador inicial
/// (a partir de User Secrets / variáveis de ambiente) e os serviços demonstrativos.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("StudioHair.DbInitializer");
        var db = provider.GetRequiredService<ApplicationDbContext>();
        var databaseOptions = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var clock = provider.GetRequiredService<ISalonClock>();

        if (databaseOptions.ApplyMigrationsOnStartup)
        {
            if (!db.Database.GetMigrations().Any())
            {
                throw new InvalidOperationException(
                    "Nenhuma migration foi encontrada. No Console do Gerenciador de Pacotes execute " +
                    "'Add-Migration InitialCreate' e depois 'Update-Database' (veja o README.md).");
            }

            await db.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Migrations aplicadas.");
        }

        await SeedRolesAsync(provider.GetRequiredService<RoleManager<IdentityRole>>(), logger);
        await SeedAdminAsync(
            provider.GetRequiredService<UserManager<ApplicationUser>>(),
            provider.GetRequiredService<IOptions<AdminUserOptions>>().Value,
            clock,
            logger);

        if (databaseOptions.SeedDemoServices)
        {
            await SeedServicesAsync(db, clock, logger, cancellationToken);
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        foreach (var role in AppRoles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (result.Succeeded)
            {
                logger.LogInformation("Role {Role} criada.", role);
            }
            else
            {
                logger.LogError("Falha ao criar a role {Role}: {Errors}", role, Describe(result));
            }
        }
    }

    private static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager,
        AdminUserOptions options,
        ISalonClock clock,
        ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
        {
            logger.LogWarning(
                "Administrador inicial não configurado. Defina AdminUser:Email e AdminUser:Password " +
                "nos User Secrets ou nas variáveis de ambiente AdminUser__Email e AdminUser__Password.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(options.Email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = options.Email,
                Email = options.Email,
                EmailConfirmed = true,
                Name = string.IsNullOrWhiteSpace(options.Name) ? "Administrador" : options.Name,
                RegistrationDate = clock.Now
            };

            var created = await userManager.CreateAsync(admin, options.Password);
            if (!created.Succeeded)
            {
                logger.LogError("Não foi possível criar o administrador inicial: {Errors}", Describe(created));
                return;
            }

            logger.LogInformation("Administrador inicial {Email} criado.", options.Email);
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }
    }

    private static async Task SeedServicesAsync(
        ApplicationDbContext db,
        ISalonClock clock,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (await db.Services.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Services.AddRange(DemoData.Services(clock.Now));
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Serviços demonstrativos cadastrados.");
    }

    private static string Describe(IdentityResult result) =>
        string.Join("; ", result.Errors.Select(e => e.Description));
}
