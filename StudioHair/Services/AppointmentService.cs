using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using StudioHair.Data;
using StudioHair.Infrastructure;
using StudioHair.Models;

namespace StudioHair.Services;

/// <summary>
/// Operações de agendamento com as regras de negócio aplicadas no servidor.
/// </summary>
public interface IAppointmentService
{
    /// <summary>Reserva um horário. Preço e duração vêm do banco; o término é calculado no servidor.</summary>
    Task<OperationResult<Appointment>> BookAsync(string userId, int serviceId, DateTime start, string? notes, CancellationToken cancellationToken = default);

    /// <summary>Cancelamento pelo próprio cliente, respeitando a política de antecedência.</summary>
    Task<OperationResult> CancelByClientAsync(int appointmentId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Alteração de status pelo administrador (confirmar, cancelar, concluir).</summary>
    Task<OperationResult> ChangeStatusAsync(int appointmentId, AppointmentStatus newStatus, CancellationToken cancellationToken = default);

    /// <summary>Reagendamento pelo administrador, mantendo preço e duração da reserva original.</summary>
    Task<OperationResult> RescheduleAsync(int appointmentId, DateTime newStart, CancellationToken cancellationToken = default);

    /// <summary>Exclusão definitiva — permitida apenas para agendamentos cancelados.</summary>
    Task<OperationResult> DeleteAsync(int appointmentId, CancellationToken cancellationToken = default);

    bool CanClientCancel(Appointment appointment, [NotNullWhen(false)] out string? reason);
}

public sealed class AppointmentService(
    ApplicationDbContext db,
    IScheduleService schedule,
    BusinessHours hours,
    ISalonClock clock,
    ILogger<AppointmentService> logger) : IAppointmentService
{
    public const int NotesMaxLength = 300;

    /// <summary>
    /// Bloqueio exclusivo da agenda dentro da transação (sp_getapplock).
    /// Garante que duas reservas simultâneas nunca validem o mesmo horário ao mesmo tempo.
    /// </summary>
    private const string ScheduleLockSql = """
        DECLARE @result int;
        EXEC @result = sp_getapplock @Resource = N'StudioHair:Agenda', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000;
        IF @result < 0
            THROW 51000, N'A agenda está ocupada no momento. Tente novamente.', 1;
        """;

    private const string ConcurrencyMessage =
        "Este agendamento foi alterado por outra pessoa enquanto você o visualizava. Atualize a página e tente novamente.";

    public async Task<OperationResult<Appointment>> BookAsync(
        string userId,
        int serviceId,
        DateTime start,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return OperationResult<Appointment>.Fail("Faça login para realizar um agendamento.");
        }

        notes = NormalizeNotes(notes);
        if (notes is { Length: > NotesMaxLength })
        {
            return OperationResult<Appointment>.Fail($"As observações podem ter no máximo {NotesMaxLength} caracteres.");
        }

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Database.ExecuteSqlRawAsync(ScheduleLockSql, cancellationToken);

            // Os dados críticos são lidos do banco no momento da confirmação — nunca do navegador.
            var service = await db.Services.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == serviceId, cancellationToken);

            if (service is null || !service.IsActive)
            {
                return OperationResult<Appointment>.Fail("O serviço selecionado está indisponível.");
            }

            // Revalida todas as regras (data, expediente e conflito) dentro do bloqueio.
            var check = await schedule.CheckSlotAsync(start, service.DurationMinutes, null, cancellationToken);
            if (!check.IsValid)
            {
                return OperationResult<Appointment>.Fail(check.ErrorMessage!);
            }

            var appointment = new Appointment
            {
                UserId = userId,
                ServiceId = service.Id,
                AppointmentDate = start,
                DurationMinutes = service.DurationMinutes,                                  // REGRA 1 / 3
                EndDate = SchedulingRules.CalculateEnd(start, service.DurationMinutes),     // REGRA 1
                PriceAtBooking = service.Price,                                             // REGRA 3
                Status = hours.InitialStatus,
                Notes = notes,
                CreatedAt = clock.Now
            };

            db.Appointments.Add(appointment);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Agendamento {AppointmentId} criado para o usuário {UserId}: serviço {ServiceId} em {Start}.",
                appointment.Id, userId, service.Id, start);

            return OperationResult<Appointment>.Ok(appointment);
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or TimeoutException)
        {
            logger.LogError(ex, "Erro ao criar agendamento do usuário {UserId} para o serviço {ServiceId}.", userId, serviceId);
            return OperationResult<Appointment>.Fail("Ocorreu um erro ao realizar o agendamento. Tente novamente em instantes.");
        }
    }

    public async Task<OperationResult> CancelByClientAsync(
        int appointmentId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        // O filtro por UserId impede que um cliente cancele agendamentos de outra pessoa.
        var appointment = await db.Appointments
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.UserId == userId, cancellationToken);

        if (appointment is null)
        {
            return OperationResult.NotFound();
        }

        if (!CanClientCancel(appointment, out var reason))
        {
            return OperationResult.Fail(reason);
        }

        var now = clock.Now;
        appointment.Status = AppointmentStatus.Cancelado;
        appointment.CancelledAt = now;
        appointment.UpdatedAt = now;

        return await SaveAsync(appointmentId, cancellationToken);
    }

    public async Task<OperationResult> ChangeStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken);
        if (appointment is null)
        {
            return OperationResult.NotFound();
        }

        if (appointment.Status == newStatus)
        {
            return OperationResult.Fail($"O agendamento já está {newStatus.GetDisplayName().ToLowerInvariant()}.");
        }

        if (!SchedulingRules.AllowedTransitions(appointment.Status).Contains(newStatus))
        {
            return OperationResult.Fail(
                $"Não é possível alterar um agendamento {appointment.Status.GetDisplayName().ToLowerInvariant()} " +
                $"para {newStatus.GetDisplayName().ToLowerInvariant()}.");
        }

        var now = clock.Now;
        if (newStatus == AppointmentStatus.Concluido && appointment.AppointmentDate > now)
        {
            return OperationResult.Fail(
                $"Só é possível marcar como concluído após o início do atendimento ({DisplayFormat.DateTimeShort(appointment.AppointmentDate)}).");
        }

        appointment.Status = newStatus;
        appointment.UpdatedAt = now;
        if (newStatus == AppointmentStatus.Cancelado)
        {
            appointment.CancelledAt = now;
        }

        return await SaveAsync(appointmentId, cancellationToken);
    }

    public async Task<OperationResult> RescheduleAsync(
        int appointmentId,
        DateTime newStart,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Database.ExecuteSqlRawAsync(ScheduleLockSql, cancellationToken);

            var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken);
            if (appointment is null)
            {
                return OperationResult.NotFound();
            }

            if (!SchedulingRules.IsActive(appointment.Status))
            {
                return OperationResult.Fail("Somente agendamentos pendentes ou confirmados podem ser reagendados.");
            }

            if (appointment.AppointmentDate == newStart)
            {
                return OperationResult.Fail("Escolha um horário diferente do atual.");
            }

            // A duração preservada na reserva é usada — e o próprio agendamento é ignorado na checagem de conflito.
            var check = await schedule.CheckSlotAsync(newStart, appointment.DurationMinutes, appointment.Id, cancellationToken);
            if (!check.IsValid)
            {
                return OperationResult.Fail(check.ErrorMessage!);
            }

            appointment.AppointmentDate = newStart;
            appointment.EndDate = SchedulingRules.CalculateEnd(newStart, appointment.DurationMinutes);
            appointment.UpdatedAt = clock.Now;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return OperationResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult.Fail(ConcurrencyMessage);
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or TimeoutException)
        {
            logger.LogError(ex, "Erro ao reagendar o agendamento {AppointmentId}.", appointmentId);
            return OperationResult.Fail("Ocorreu um erro ao reagendar. Tente novamente em instantes.");
        }
    }

    public async Task<OperationResult> DeleteAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken);
        if (appointment is null)
        {
            return OperationResult.NotFound();
        }

        if (appointment.Status != AppointmentStatus.Cancelado)
        {
            return OperationResult.Fail(
                "Somente agendamentos cancelados podem ser excluídos. Agendamentos ativos ou concluídos fazem parte do histórico do salão.");
        }

        db.Appointments.Remove(appointment);
        return await SaveAsync(appointmentId, cancellationToken);
    }

    public bool CanClientCancel(Appointment appointment, [NotNullWhen(false)] out string? reason)
    {
        if (!SchedulingRules.IsActive(appointment.Status))
        {
            reason = $"Este agendamento está {appointment.Status.GetDisplayName().ToLowerInvariant()} e não pode mais ser cancelado.";
            return false;
        }

        var deadline = appointment.AppointmentDate.AddHours(-hours.CancellationMinHours);
        if (clock.Now > deadline)
        {
            reason = $"O cancelamento pelo cliente só é permitido com pelo menos {hours.CancellationMinHours} horas de antecedência. " +
                     "Entre em contato com o salão.";
            return false;
        }

        reason = null;
        return true;
    }

    private async Task<OperationResult> SaveAsync(int appointmentId, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return OperationResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult.Fail(ConcurrencyMessage);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Erro ao salvar o agendamento {AppointmentId}.", appointmentId);
            return OperationResult.Fail("Ocorreu um erro ao salvar as alterações do agendamento. Tente novamente.");
        }
    }

    private static string? NormalizeNotes(string? notes)
    {
        var trimmed = notes?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
