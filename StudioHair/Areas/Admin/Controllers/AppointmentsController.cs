using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudioHair.Data;
using StudioHair.Infrastructure;
using StudioHair.Models;
using StudioHair.Services;
using StudioHair.ViewModels;

namespace StudioHair.Areas.Admin.Controllers;

/// <summary>
/// Gerenciamento de todos os agendamentos (somente administradores).
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
[Route("admin/agendamentos")]
public class AppointmentsController(
    ApplicationDbContext db,
    IAppointmentService appointments,
    IScheduleService schedule,
    BusinessHours businessHours,
    ISalonClock clock) : Controller
{
    private const int PageSize = 15;
    private const string AccentInsensitiveCollation = "Latin1_General_CI_AI";

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery(Name = "busca")] string? search,
        [FromQuery(Name = "data")] string? date,
        [FromQuery(Name = "servicoId")] int? serviceId,
        [FromQuery(Name = "status")] AppointmentStatus? status,
        [FromQuery(Name = "periodo")] string? period,
        [FromQuery(Name = "pagina")] int page = 1)
    {
        var now = clock.Now;
        var query = db.Appointments.AsNoTracking();

        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var term = search;
            query = query.Where(a =>
                EF.Functions.Collate(a.User!.Name, AccentInsensitiveCollation).Contains(term) ||
                a.User.Email!.Contains(term));
        }

        if (DisplayFormat.TryParseIsoDate(date, out var day))
        {
            var dayStart = day.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            query = query.Where(a => a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd);
        }
        else
        {
            date = null;
        }

        if (serviceId.HasValue)
        {
            query = query.Where(a => a.ServiceId == serviceId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        period = period is "proximos" or "passados" ? period : "todos";
        query = period switch
        {
            "proximos" => query.Where(a => a.AppointmentDate >= now).OrderBy(a => a.AppointmentDate),
            "passados" => query.Where(a => a.AppointmentDate < now).OrderByDescending(a => a.AppointmentDate),
            _ => date is not null ? query.OrderBy(a => a.AppointmentDate) : query.OrderByDescending(a => a.AppointmentDate)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ProjectToListItem()
            .ToListAsync();

        var services = await db.Services.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Name, s.IsActive })
            .ToListAsync();

        var model = new AdminAppointmentsViewModel
        {
            Search = search,
            Date = date,
            ServiceId = serviceId,
            Status = status,
            Period = period,
            Items = items,
            Page = page,
            TotalPages = totalPages,
            TotalCount = total,
            Now = now,
            ServiceOptions = services.Select(s => new SelectListItem(
                s.IsActive ? s.Name : $"{s.Name} (inativo)",
                s.Id.ToString(),
                s.Id == serviceId))
        };

        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var item = await db.Appointments.AsNoTracking()
            .Where(a => a.Id == id)
            .ProjectToListItem()
            .FirstOrDefaultAsync();

        if (item is null)
        {
            return NotFound();
        }

        return View(new AppointmentDetailsViewModel
        {
            Appointment = item,
            AllowedTransitions = SchedulingRules.AllowedTransitions(item.Status),
            CanComplete = item.Start <= clock.Now,
            IsAdminView = true
        });
    }

    [HttpPost("{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus([FromRoute] int id, [FromForm(Name = "novoStatus")] AppointmentStatus? newStatus, string? returnUrl)
    {
        if (newStatus is null)
        {
            TempData["Error"] = "Selecione o novo status.";
        }
        else
        {
            var result = await appointments.ChangeStatusAsync(id, newStatus.Value);
            if (result.IsNotFound)
            {
                return NotFound();
            }

            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? newStatus.Value switch
                {
                    AppointmentStatus.Confirmado => "Agendamento confirmado com sucesso.",
                    AppointmentStatus.Cancelado => "Agendamento cancelado com sucesso. O horário foi liberado na agenda.",
                    AppointmentStatus.Concluido => "Agendamento marcado como concluído.",
                    _ => "Status atualizado com sucesso."
                }
                : result.ErrorMessage;
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("{id:int}/reagendar")]
    public async Task<IActionResult> Reschedule([FromRoute] int id, [FromQuery(Name = "data")] string? date)
    {
        var item = await db.Appointments.AsNoTracking()
            .Where(a => a.Id == id)
            .ProjectToListItem()
            .FirstOrDefaultAsync();

        if (item is null)
        {
            return NotFound();
        }

        if (!SchedulingRules.IsActive(item.Status))
        {
            TempData["Error"] = "Somente agendamentos pendentes ou confirmados podem ser reagendados.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var selectedDate = DisplayFormat.TryParseIsoDate(date, out var parsed)
            ? parsed
            : (DateOnly.FromDateTime(item.Start) < clock.Today ? clock.Today : DateOnly.FromDateTime(item.Start));

        var window = businessHours.GetWindow(selectedDate);
        string? message = null;
        IReadOnlyList<TimeSlot> slots = [];

        if (selectedDate < schedule.MinBookingDate)
        {
            message = "Não é possível agendar em uma data passada.";
        }
        else if (selectedDate > schedule.MaxBookingDate)
        {
            message = $"Os agendamentos podem ser feitos com até {businessHours.MaxDaysInAdvance} dias de antecedência.";
        }
        else if (window is null)
        {
            message = "O salão não funciona neste dia. Escolha outra data.";
        }
        else
        {
            // Usa a duração preservada na reserva e ignora o próprio agendamento na checagem de conflitos.
            slots = await schedule.GetSlotsAsync(selectedDate, item.DurationMinutes, item.Id);
            if (!slots.Any(s => s.IsAvailable))
            {
                message = "Não há horários livres nesta data para a duração deste atendimento.";
            }
        }

        return View(new RescheduleViewModel
        {
            Appointment = item,
            SelectedDate = selectedDate,
            MinDate = schedule.MinBookingDate,
            MaxDate = schedule.MaxBookingDate,
            Window = window,
            Slots = slots,
            DateMessage = message
        });
    }

    [HttpPost("{id:int}/reagendar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule([FromRoute] int id, [FromForm(Name = "data")] string? date, [FromForm(Name = "hora")] string? time)
    {
        if (!DisplayFormat.TryParseIsoDate(date, out var day) || !DisplayFormat.TryParseIsoTime(time, out var hour))
        {
            TempData["Error"] = "Selecione uma data e um horário válidos.";
            return RedirectToAction(nameof(Reschedule), new { id, data = date });
        }

        var result = await appointments.RescheduleAsync(id, day.ToDateTime(hour));
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Reschedule), new { id, data = date });
        }

        TempData["Success"] = $"Agendamento reagendado para {DisplayFormat.DateTimeShort(day.ToDateTime(hour))}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("{id:int}/excluir")]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var item = await db.Appointments.AsNoTracking()
            .Where(a => a.Id == id)
            .ProjectToListItem()
            .FirstOrDefaultAsync();

        if (item is null)
        {
            return NotFound();
        }

        return View(item);
    }

    [HttpPost("{id:int}/excluir")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        var result = await appointments.DeleteAsync(id);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = "Registro de agendamento cancelado excluído com sucesso.";
        return RedirectToAction(nameof(Index));
    }
}
