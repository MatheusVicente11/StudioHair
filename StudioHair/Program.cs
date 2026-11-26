using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudioHair.Configuration;
using StudioHair.Data;
using StudioHair.Infrastructure;
using StudioHair.Models;
using StudioHair.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Banco de dados (SQL Server)
// ---------------------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("A connection string 'DefaultConnection' não foi encontrada no appsettings.json.");

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

// ---------------------------------------------------------------------------
// Autenticação e autorização (ASP.NET Core Identity com roles)
// ---------------------------------------------------------------------------
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<PortugueseIdentityErrorDescriber>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.Cookie.Name = "StudioHair.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// ---------------------------------------------------------------------------
// Configurações e serviços de negócio
// ---------------------------------------------------------------------------
builder.Services.Configure<SalonOptions>(builder.Configuration.GetSection(SalonOptions.SectionName));
builder.Services.Configure<AdminUserOptions>(builder.Configuration.GetSection(AdminUserOptions.SectionName));
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection(DatabaseOptions.SectionName));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISalonClock, SalonClock>();
builder.Services.AddSingleton<BusinessHours>();
builder.Services.AddScoped<IScheduleService, ScheduleService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IImageStorageService, ImageStorageService>();

builder.Services.AddControllersWithViews(options =>
{
    // Proteção antiforgery em todas as requisições POST/PUT/DELETE dos controllers.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.ModelBinderProviders.Insert(0, new FlexibleDecimalModelBinderProvider());

    // Mensagens de model binding em português (também usadas na validação do lado do cliente).
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Este campo é obrigatório.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"O valor '{value}' não é válido para {field}.");
    messages.SetMissingBindRequiredValueAccessor(field => $"O campo {field} é obrigatório.");
    messages.SetMissingKeyOrValueAccessor(() => "Informe um valor.");
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "Os dados da requisição são obrigatórios.");
    messages.SetUnknownValueIsInvalidAccessor(field => $"O valor informado para {field} é inválido.");
    messages.SetValueIsInvalidAccessor(value => $"O valor '{value}' é inválido.");
    messages.SetValueMustBeANumberAccessor(field => $"O campo {field} deve ser um número.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"O valor '{value}' não é válido.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "O valor informado é inválido.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "O campo deve ser um número.");
});
builder.Services.AddRazorPages();

var app = builder.Build();

// ---------------------------------------------------------------------------
// Cultura pt-BR (moeda R$, datas dd/MM/yyyy)
// ---------------------------------------------------------------------------
var culture = CultureInfo.GetCultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = [culture],
    SupportedUICultures = [culture]
});

// ---------------------------------------------------------------------------
// Pipeline HTTP
// ---------------------------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

// Migrations, roles, administrador inicial e serviços demonstrativos.
await DbInitializer.InitializeAsync(app.Services);

app.Run();
