namespace StudioHair.Configuration;

/// <summary>
/// Credenciais do administrador inicial (seção "AdminUser").
/// Os valores devem vir de User Secrets ou variáveis de ambiente — nunca do repositório.
/// </summary>
public sealed class AdminUserOptions
{
    public const string SectionName = "AdminUser";

    public string Name { get; set; } = "Administrador StudioHair";
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Opções de inicialização do banco (seção "Database").
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Aplica as migrations pendentes ao iniciar a aplicação.</summary>
    public bool ApplyMigrationsOnStartup { get; set; } = true;

    /// <summary>Cadastra os serviços demonstrativos quando a tabela de serviços estiver vazia.</summary>
    public bool SeedDemoServices { get; set; } = true;
}
