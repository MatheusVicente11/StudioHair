using Microsoft.EntityFrameworkCore;
using StudioHair.Data;
using StudioHair.Models;

namespace StudioHair.Services;

/// <summary>Horário oferecido na agenda para um serviço.</summary>
public sealed record TimeSlot(DateTime Start, DateTime End, bool IsAvailable);

/// <summary>Resumo de disponibilidade de um dia.</summary>
public sealed record DayAvailability(DateOnly Date, bool IsOpen, int AvailableSlots);

/// <summary>
/// Cálculo de horários disponíveis e validação das regras de agenda (REGRAS 1, 2 e 4).
/// </summary>
public interface IScheduleService
{
    DateOnly MinBookingDate { get; }

    DateOnly MaxBookingDate { get; }

    /// <summary>Valida data passada, dia fechado, horário de funcionamento e alinhamento — sem consultar o banco.</summary>
    ScheduleCheck CheckRules(DateTime start, int durationMinutes);

    /// <summary>Valida as regras e verifica conflito com agendamentos ativos no banco.</summary>
    Task<ScheduleCheck> CheckSlotAsync(DateTime start, int durationMinutes, int? ignoreAppointmentId = null, CancellationToken cancellationToken = default);

    /// <summary>Lista os horários do dia para a duração informada, indicando quais estão livres.</summary>
    Task<IReadOnlyList<TimeSlot>> GetSlotsAsync(DateOnly date, int durationMinutes, int? ignoreAppointmentId = null, CancellationToken cancellationToken = default);

    /// <summary>Resumo de disponibilidade para vários dias seguidos.</summary>
    Task<IReadOnlyList<DayAvailability>> GetAvailabilityAsync(DateOnly from, int days, int durationMinutes, int? ignoreAppointmentId = null, CancellationToken cancellationToken = default);
}

public sealed class ScheduleService(ApplicationDbContext db, BusinessHours hours, ISalonClock clock) : IScheduleService
{
    private sealed record BusyInterval(DateTime Start, DateTime End);

    public DateOnly MinBookingDate => clock.Today;

    public DateOnly MaxBookingDate => clock.Today.AddDays(hours.MaxDaysInAdvance);

    public ScheduleCheck CheckRules(DateTime start, int durationMinutes)
    {
        if (durationMinutes <= 0)
        {
            return ScheduleCheck.Invalid("A duração do serviço é inválida.");
        }

        var date = DateOnly.FromDateTime(start);
        if (date < clock.Today)
        {
            return ScheduleCheck.Invalid("Não é possível agendar em uma data passada.");
        }

        if (start <= clock.Now)
        {
            return ScheduleCheck.Invalid("Este horário já passou. Escolha um horário futuro.");
        }

        if (date > MaxBookingDate)
        {
            return ScheduleCheck.Invalid($"Os agendamentos podem ser feitos com até {hours.MaxDaysInAdvance} dias de antecedência.");
        }

        var window = hours.GetWindow(date);
        if (window is null)
        {
            return ScheduleCheck.Invalid(
                $"O salão não funciona neste dia ({BusinessHours.GetDayName(date.DayOfWeek).ToLowerInvariant()}). Escolha outra data.");
        }

        var opening = date.ToDateTime(window.Value.Open);
        var closing = date.ToDateTime(window.Value.Close);

        if (start < opening || start >= closing)
        {
            return ScheduleCheck.Invalid(
                $"O horário escolhido está fora do horário de funcionamento ({window.Value.Open:HH:mm} às {window.Value.Close:HH:mm}).");
        }

        // REGRA 4: a duração completa do serviço precisa caber no expediente.
        var end = SchedulingRules.CalculateEnd(start, durationMinutes);
        if (end > closing)
        {
            return ScheduleCheck.Invalid(
                $"O serviço não pode ultrapassar o horário de funcionamento. Neste dia o salão fecha às {window.Value.Close:HH:mm} " +
                $"e o serviço terminaria às {end:HH:mm}.");
        }

        var minutesFromOpening = (start - opening).TotalMinutes;
        if (start.Second != 0 || start.Millisecond != 0 || minutesFromOpening % hours.SlotIntervalMinutes != 0)
        {
            return ScheduleCheck.Invalid("Horário inválido. Escolha um dos horários disponíveis na agenda.");
        }

        return ScheduleCheck.Valid;
    }

    public async Task<ScheduleCheck> CheckSlotAsync(
        DateTime start,
        int durationMinutes,
        int? ignoreAppointmentId = null,
        CancellationToken cancellationToken = default)
    {
        var rules = CheckRules(start, durationMinutes);
        if (!rules.IsValid)
        {
            return rules;
        }

        var end = SchedulingRules.CalculateEnd(start, durationMinutes);

        // REGRA 2: NovoInicio < Existente.Fim && NovoFim > Existente.Inicio, ignorando cancelados.
        var conflicts = db.Appointments.Where(a =>
            a.Status != AppointmentStatus.Cancelado &&
            start < a.EndDate &&
            end > a.AppointmentDate);

        if (ignoreAppointmentId is int ignoreId)
        {
            conflicts = conflicts.Where(a => a.Id != ignoreId);
        }

        if (await conflicts.AnyAsync(cancellationToken))
        {
            return ScheduleCheck.Invalid("Este horário não está mais disponível. Por favor, escolha outro horário.");
        }

        return ScheduleCheck.Valid;
    }

    public async Task<IReadOnlyList<TimeSlot>> GetSlotsAsync(
        DateOnly date,
        int durationMinutes,
        int? ignoreAppointmentId = null,
        CancellationToken cancellationToken = default)
    {
        var window = hours.GetWindow(date);
        if (window is null || durationMinutes <= 0 || date < MinBookingDate || date > MaxBookingDate)
        {
            return [];
        }

        var busy = await LoadBusyAsync(
            date.ToDateTime(window.Value.Open),
            date.ToDateTime(window.Value.Close),
            ignoreAppointmentId,
            cancellationToken);

        return BuildSlots(date, window.Value, durationMinutes, busy, clock.Now);
    }

    public async Task<IReadOnlyList<DayAvailability>> GetAvailabilityAsync(
        DateOnly from,
        int days,
        int durationMinutes,
        int? ignoreAppointmentId = null,
        CancellationToken cancellationToken = default)
    {
        var first = from < MinBookingDate ? MinBookingDate : from;
        var last = first.AddDays(Math.Max(1, days) - 1);
        if (last > MaxBookingDate)
        {
            last = MaxBookingDate;
        }

        if (last < first || durationMinutes <= 0)
        {
            return [];
        }

        var busy = await LoadBusyAsync(
            first.ToDateTime(TimeOnly.MinValue),
            last.AddDays(1).ToDateTime(TimeOnly.MinValue),
            ignoreAppointmentId,
            cancellationToken);

        var now = clock.Now;
        var result = new List<DayAvailability>();
        for (var date = first; date <= last; date = date.AddDays(1))
        {
            var window = hours.GetWindow(date);
            if (window is null)
            {
                result.Add(new DayAvailability(date, false, 0));
                continue;
            }

            var available = BuildSlots(date, window.Value, durationMinutes, busy, now).Count(s => s.IsAvailable);
            result.Add(new DayAvailability(date, true, available));
        }

        return result;
    }

    private async Task<List<BusyInterval>> LoadBusyAsync(
        DateTime from,
        DateTime to,
        int? ignoreAppointmentId,
        CancellationToken cancellationToken)
    {
        var query = db.Appointments.AsNoTracking().Where(a =>
            a.Status != AppointmentStatus.Cancelado &&
            a.AppointmentDate < to &&
            a.EndDate > from);

        if (ignoreAppointmentId is int ignoreId)
        {
            query = query.Where(a => a.Id != ignoreId);
        }

        return await query
            .Select(a => new BusyInterval(a.AppointmentDate, a.EndDate))
            .ToListAsync(cancellationToken);
    }

    private List<TimeSlot> BuildSlots(
        DateOnly date,
        OpeningWindow window,
        int durationMinutes,
        IReadOnlyCollection<BusyInterval> busy,
        DateTime now)
    {
        var slots = new List<TimeSlot>();
        var opening = date.ToDateTime(window.Open);
        var closing = date.ToDateTime(window.Close);

        for (var start = opening;
             SchedulingRules.CalculateEnd(start, durationMinutes) <= closing;
             start = start.AddMinutes(hours.SlotIntervalMinutes))
        {
            if (start <= now)
            {
                continue; // horários que já passaram não são oferecidos
            }

            var end = SchedulingRules.CalculateEnd(start, durationMinutes);
            var isFree = !busy.Any(b => SchedulingRules.Overlaps(start, end, b.Start, b.End));
            slots.Add(new TimeSlot(start, end, isFree));
        }

        return slots;
    }
}
