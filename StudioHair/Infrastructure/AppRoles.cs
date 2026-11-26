namespace StudioHair.Infrastructure;

/// <summary>
/// Nomes das roles do sistema.
/// </summary>
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string User = "User";

    public static readonly string[] All = [Admin, User];
}
