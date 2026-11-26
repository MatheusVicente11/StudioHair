using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudioHair.Data;
using StudioHair.Infrastructure;
using StudioHair.Models;
using StudioHair.Services;
using StudioHair.ViewModels;

namespace StudioHair.Areas.Admin.Controllers;

/// <summary>
/// Consulta dos clientes cadastrados (somente administradores).
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
[Route("admin/clientes")]
public class ClientsController(ApplicationDbContext db, ISalonClock clock) : Controller
{
    private const string AccentInsensitiveCollation = "Latin1_General_CI_AI";

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery(Name = "busca")] string? search)
    {
        var now = clock.Now;
        var userRoleId = await db.Roles.Where(r => r.Name == AppRoles.User).Select(r => r.Id).FirstOrDefaultAsync();

        var clients = db.Users.AsNoTracking()
            .Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == userRoleId));

        var total = await clients.CountAsync();

        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var term = search;
            clients = clients.Where(u =>
                EF.Functions.Collate(u.Name, AccentInsensitiveCollation).Contains(term) ||
                u.Email!.Contains(term) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
        }

        var rows = await clients
            .OrderBy(u => u.Name)
            .Select(u => new ClientRow(
                u.Id,
                u.Name,
                u.Email,
                u.PhoneNumber,
                u.RegistrationDate,
                u.Appointments.Count(),
                u.Appointments.Count(a => a.AppointmentDate >= now &&
                                          (a.Status == AppointmentStatus.Pendente || a.Status == AppointmentStatus.Confirmado)),
                u.Appointments.Max(a => (DateTime?)a.AppointmentDate)))
            .ToListAsync();

        return View(new ClientsViewModel { Search = search, Clients = rows, TotalClients = total });
    }
}
