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
/// Painel administrativo com indicadores dinâmicos.
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
[Route("admin")]
public class DashboardController(ApplicationDbContext db, ISalonClock clock) : Controller
{
    [HttpGet("")]
    [HttpGet("painel")]
    public async Task<IActionResult> Index()
    {
        var now = clock.Now;
        var todayStart = clock.Today.ToDateTime(TimeOnly.MinValue);
        var tomorrowStart = todayStart.AddDays(1);

        var statusCounts = await db.Appointments.AsNoTracking()
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int CountOf(AppointmentStatus status) => statusCounts.FirstOrDefault(s => s.Status == status)?.Count ?? 0;

        var userRoleId = await db.Roles
            .Where(r => r.Name == AppRoles.User)
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        var totalClients = userRoleId is null ? 0 : await db.UserRoles.CountAsync(ur => ur.RoleId == userRoleId);

        var completedRevenue = await db.Appointments
            .Where(a => a.Status == AppointmentStatus.Concluido)
            .SumAsync(a => (decimal?)a.PriceAtBooking) ?? 0m;

        var expectedRevenue = await db.Appointments
            .Where(a => (a.Status == AppointmentStatus.Pendente || a.Status == AppointmentStatus.Confirmado) && a.AppointmentDate >= now)
            .SumAsync(a => (decimal?)a.PriceAtBooking) ?? 0m;

        var today = await db.Appointments.AsNoTracking()
            .Where(a => a.AppointmentDate >= todayStart && a.AppointmentDate < tomorrowStart && a.Status != AppointmentStatus.Cancelado)
            .OrderBy(a => a.AppointmentDate)
            .ProjectToListItem()
            .ToListAsync();

        var upcoming = await db.Appointments.AsNoTracking()
            .Where(a => a.AppointmentDate >= tomorrowStart &&
                        (a.Status == AppointmentStatus.Pendente || a.Status == AppointmentStatus.Confirmado))
            .OrderBy(a => a.AppointmentDate)
            .Take(8)
            .ProjectToListItem()
            .ToListAsync();

        var topServices = await db.Appointments.AsNoTracking()
            .Where(a => a.Status != AppointmentStatus.Cancelado)
            .GroupBy(a => a.Service!.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync();

        var model = new DashboardViewModel
        {
            TotalServices = await db.Services.CountAsync(),
            ActiveServices = await db.Services.CountAsync(s => s.IsActive),
            TotalClients = totalClients,
            TotalAppointments = statusCounts.Sum(s => s.Count),
            Pending = CountOf(AppointmentStatus.Pendente),
            Confirmed = CountOf(AppointmentStatus.Confirmado),
            Cancelled = CountOf(AppointmentStatus.Cancelado),
            Completed = CountOf(AppointmentStatus.Concluido),
            CompletedRevenue = completedRevenue,
            ExpectedRevenue = expectedRevenue,
            Today = today,
            Upcoming = upcoming,
            TopServices = topServices.Select(t => (t.Name, t.Count)).ToList(),
            Now = now
        };

        return View(model);
    }
}
