using StudioHair.Models;

namespace StudioHair.Services;

/// <summary>
/// Regras puras de agenda (sem acesso a banco), reutilizadas pelos serviços e pelas telas.
/// </summary>
public static class SchedulingRules
{
    /// <summary>REGRA 1 — EndDate = AppointmentDate + DurationMinutes.</summary>
    public static DateTime CalculateEnd(DateTime start, int durationMinutes) => start.AddMinutes(durationMinutes);

    /// <summary>
    /// REGRA 2 — Dois intervalos se sobrepõem quando
    /// NovoInicio &lt; Existente.Fim &amp;&amp; NovoFim &gt; Existente.Inicio.
    /// Intervalos consecutivos (um termina às 16:00 e outro começa às 16:00) não se sobrepõem.
    /// </summary>
    public static bool Overlaps(DateTime newStart, DateTime newEnd, DateTime existingStart, DateTime existingEnd) =>
        newStart < existingEnd && newEnd > existingStart;

    /// <summary>
    /// Agendamentos cancelados não bloqueiam horários. Pendentes e confirmados bloqueiam;
    /// concluídos também, pois o horário já foi efetivamente utilizado.
    /// </summary>
    public static bool BlocksSchedule(AppointmentStatus status) => status != AppointmentStatus.Cancelado;

    /// <summary>Agendamento ainda "em aberto" (pode ser cancelado, confirmado ou reagendado).</summary>
    public static bool IsActive(AppointmentStatus status) =>
        status is AppointmentStatus.Pendente or AppointmentStatus.Confirmado;

    /// <summary>Transições de status permitidas ao administrador.</summary>
    public static IReadOnlyList<AppointmentStatus> AllowedTransitions(AppointmentStatus current) => current switch
    {
        AppointmentStatus.Pendente => new[] { AppointmentStatus.Confirmado, AppointmentStatus.Cancelado, AppointmentStatus.Concluido },
        AppointmentStatus.Confirmado => new[] { AppointmentStatus.Cancelado, AppointmentStatus.Concluido },
        _ => Array.Empty<AppointmentStatus>()
    };
}
