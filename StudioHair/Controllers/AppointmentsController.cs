using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudioHair.Data;
using StudioHair.Infrastructure;
using StudioHair.Models;
using StudioHair.Services;
using StudioHair.ViewModels;

namespace StudioHair.Controllers;

/// <summary>
/// Fluxo de agendamento e área "Meus agendamentos" do cliente autenticado.
/// Todas as consultas são filtradas pelo UserId do usuário logado (nunca por um valor do formulário).
/// </summary>
[Authorize]
[Route("agendamentos")]
public class AppointmentsController(
    ApplicationDbContext db,
    IScheduleService schedule,
    IAppointmentService appointments,
    UserManager<ApplicationUser> userManager,
    BusinessHours businessHours,
    ISalonClock clock) : Controller
{
    private string CurrentUserId => userManager.GetUserId(User)
        ?? throw new InvalidOperationException("Usuário autenticado sem identificador.");

    // -----------------------------------------------------------------------
    // Meus agendamentos
    // -----------------------------------------------------------------------

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery(Name = "status")] AppointmentStatus? status, [FromQuery(Name = "novo")] int? highlightId)
    {
        var userId = CurrentUserId;
        var query = db.Appointments.AsNoTracking().Where(a => a.UserId == userId);
        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        var items = await query
            .OrderBy(a => a.AppointmentDate)
            .ProjectToListItem()
            .ToListAsync();

        var now = clock.Now;
        foreach (var item in items)
        {
            FillCancelInfo(item);
        }

        var model = new MyAppointmentsViewModel
        {
            Upcoming = items.Where(i => i.End > now && SchedulingRules.IsActive(i.Status)).ToList(),
            History = items.Where(i => !(i.End > now && SchedulingRules.IsActive(i.Status)))
                           .OrderByDescending(i => i.Start)
                           .ToList(),
            StatusFilter = status,
            HighlightId = highlightId,
            CancellationMinHours = businessHours.CancellationMinHours
        };

        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var userId = CurrentUserId;
        var item = await db.Appointments.AsNoTracking()
            .Where(a => a.Id == id && a.UserId == userId)
            .ProjectToListItem()
            .FirstOrDefaultAsync();

        if (item is null)
        {
            return NotFound();
        }

        FillCancelInfo(item);
        return View(new AppointmentDetailsViewModel { Appointment = item });
    }

    [HttpPost("{id:int}/cancelar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel([FromRoute] int id, string? returnUrl)
    {
        var result = await appointments.CancelByClientAsync(id, CurrentUserId);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Success"] = "Agendamento cancelado com sucesso. O horário foi liberado na agenda.";
        }
        else
        {
            TempData["Error"] = result.ErrorMessage;
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    // -----------------------------------------------------------------------
    // Fluxo de agendamento: 1) serviço → 2) data e horário → 3) confirmação
    // -----------------------------------------------------------------------

    [HttpGet("novo")]
    public async Task<IActionResult> New()
    {
        var services = await db.Services.AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Category)
            .ThenBy(s => s.Name)
            .ToListAsync();

        return View(new ChooseServiceViewModel { Services = services });
    }

    [HttpGet("agendar/{serviceId:int}")]
    public async Task<IActionResult> Schedule(int serviceId, [FromQuery(Name = "data")] string? date)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        if (service is null)
        {
            return NotFound();
        }

        if (!service.IsActive)
        {
            TempData["Error"] = "O serviço selecionado está indisponível.";
            return RedirectToAction(nameof(New));
        }

        var nextDays = await schedule.GetAvailabilityAsync(clock.Today, 14, service.DurationMinutes);
        string? dateMessage = null;
        DateOnly selectedDate;

        if (string.IsNullOrWhiteSpace(date))
        {
            // Sem data informada: sugere o primeiro dia com horários livres.
            selectedDate = nextDays.FirstOrDefault(d => d.AvailableSlots > 0)?.Date ?? clock.Today;
        }
        else if (!DisplayFormat.TryParseIsoDate(date, out selectedDate))
        {
            selectedDate = clock.Today;
            dateMessage = "Data inválida. Selecione uma data no calendário.";
        }

        var window = businessHours.GetWindow(selectedDate);
        IReadOnlyList<TimeSlot> slots = [];

        if (dateMessage is null)
        {
            if (selectedDate < schedule.MinBookingDate)
            {
                dateMessage = "Não é possível agendar em uma data passada.";
            }
            else if (selectedDate > schedule.MaxBookingDate)
            {
                dateMessage = $"Os agendamentos podem ser feitos com até {businessHours.MaxDaysInAdvance} dias de antecedência.";
            }
            else if (window is null)
            {
                dateMessage = $"O salão não funciona neste dia ({BusinessHours.GetDayName(selectedDate.DayOfWeek).ToLowerInvariant()}). Escolha outra data.";
            }
            else
            {
                slots = await schedule.GetSlotsAsync(selectedDate, service.DurationMinutes);
                if (slots.Count == 0)
                {
                    dateMessage = "Não há mais horários para este serviço nesta data. Escolha outro dia.";
                }
                else if (!slots.Any(s => s.IsAvailable))
                {
                    dateMessage = "Todos os horários desta data já estão reservados. Escolha outro dia.";
                }
            }
        }

        var model = new BookingScheduleViewModel
        {
            Service = service,
            SelectedDate = selectedDate,
            MinDate = schedule.MinBookingDate,
            MaxDate = schedule.MaxBookingDate,
            Window = window,
            Slots = slots,
            NextDays = nextDays,
            DateMessage = dateMessage
        };

        return View(model);
    }

    [HttpGet("confirmar")]
    public async Task<IActionResult> Confirm(
        [FromQuery(Name = "servicoId")] int serviceId,
        [FromQuery(Name = "data")] string? date,
        [FromQuery(Name = "hora")] string? time)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        if (service is null)
        {
            return NotFound();
        }

        if (!service.IsActive)
        {
            TempData["Error"] = "O serviço selecionado está indisponível.";
            return RedirectToAction(nameof(New));
        }

        if (!TryBuildStart(date, time, out var start))
        {
            TempData["Error"] = "Selecione uma data e um horário válidos.";
            return RedirectToAction(nameof(Schedule), new { serviceId, data = date });
        }

        // Validação antecipada (a validação definitiva acontece novamente no POST, dentro do bloqueio).
        var check = await schedule.CheckSlotAsync(start, service.DurationMinutes);
        if (!check.IsValid)
        {
            TempData["Error"] = check.ErrorMessage;
            return RedirectToAction(nameof(Schedule), new { serviceId, data = date });
        }

        return View(new BookingConfirmViewModel
        {
            Service = service,
            Start = start,
            End = SchedulingRules.CalculateEnd(start, service.DurationMinutes),
            CancellationMinHours = businessHours.CancellationMinHours
        });
    }

    [HttpPost("reservar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(BookingInputModel input)
    {
        if (!ModelState.IsValid || input.ServiceId is null)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                                ?? "Dados do agendamento inválidos.";
            return input.ServiceId is int sid
                ? RedirectToAction(nameof(Schedule), new { serviceId = sid, data = input.Date })
                : RedirectToAction(nameof(New));
        }

        if (!TryBuildStart(input.Date, input.Time, out var start))
        {
            TempData["Error"] = "Selecione uma data e um horário válidos.";
            return RedirectToAction(nameof(Schedule), new { serviceId = input.ServiceId, data = input.Date });
        }

        // O UserId vem do usuário autenticado; preço, duração e término são definidos no servidor.
        var result = await appointments.BookAsync(CurrentUserId, input.ServiceId.Value, start, input.Notes);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
            var serviceIsBookable = await db.Services.AnyAsync(s => s.Id == input.ServiceId.Value && s.IsActive);
            return serviceIsBookable
                ? RedirectToAction(nameof(Schedule), new { serviceId = input.ServiceId, data = input.Date })
                : RedirectToAction(nameof(New));
        }

        TempData["Success"] = "Agendamento realizado com sucesso!";
        return RedirectToAction(nameof(Index), new { novo = result.Value!.Id });
    }

    private static bool TryBuildStart(string? date, string? time, out DateTime start)
    {
        start = default;
        if (!DisplayFormat.TryParseIsoDate(date, out var day) || !DisplayFormat.TryParseIsoTime(time, out var hour))
        {
            return false;
        }

        start = day.ToDateTime(hour);
        return true;
    }

    private void FillCancelInfo(AppointmentListItem item)
    {
        var probe = new Appointment { AppointmentDate = item.Start, Status = item.Status };
        item.CanCancel = appointments.CanClientCancel(probe, out var reason);
        item.CancelBlockedReason = reason;
    }
}
