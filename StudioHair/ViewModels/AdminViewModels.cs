using Microsoft.AspNetCore.Mvc.Rendering;
using StudioHair.Models;
using StudioHair.Services;

namespace StudioHair.ViewModels;

/// <summary>Indicadores do painel administrativo.</summary>
public sealed class DashboardViewModel
{
    public int TotalServices { get; init; }

    public int ActiveServices { get; init; }

    public int TotalClients { get; init; }

    public int TotalAppointments { get; init; }

    public int Pending { get; init; }

    public int Confirmed { get; init; }

    public int Cancelled { get; init; }

    public int Completed { get; init; }

    public decimal CompletedRevenue { get; init; }

    public decimal ExpectedRevenue { get; init; }

    public IReadOnlyList<AppointmentListItem> Today { get; init; } = [];

    public IReadOnlyList<AppointmentListItem> Upcoming { get; init; } = [];

    public IReadOnlyList<(string ServiceName, int Count)> TopServices { get; init; } = [];

    public DateTime Now { get; init; }
}

/// <summary>Listagem administrativa de agendamentos com busca, filtros e paginação.</summary>
public sealed class AdminAppointmentsViewModel
{
    public string? Search { get; init; }

    public string? Date { get; init; }

    public int? ServiceId { get; init; }

    public AppointmentStatus? Status { get; init; }

    public string Period { get; init; } = "todos";

    public IReadOnlyList<AppointmentListItem> Items { get; init; } = [];

    public IEnumerable<SelectListItem> ServiceOptions { get; init; } = [];

    public int Page { get; init; } = 1;

    public int TotalPages { get; init; } = 1;

    public int TotalCount { get; init; }

    public DateTime Now { get; init; }

    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(Search) || !string.IsNullOrWhiteSpace(Date) || ServiceId.HasValue || Status.HasValue || Period != "todos";
}

/// <summary>Reagendamento de um atendimento pelo administrador.</summary>
public sealed class RescheduleViewModel
{
    public required AppointmentListItem Appointment { get; init; }

    public DateOnly SelectedDate { get; init; }

    public DateOnly MinDate { get; init; }

    public DateOnly MaxDate { get; init; }

    public OpeningWindow? Window { get; init; }

    public IReadOnlyList<TimeSlot> Slots { get; init; } = [];

    public string? DateMessage { get; init; }
}

public sealed record ClientRow(
    string Id,
    string Name,
    string? Email,
    string? Phone,
    DateTime RegistrationDate,
    int AppointmentsCount,
    int ActiveAppointments,
    DateTime? LastAppointment);

public sealed class ClientsViewModel
{
    public string? Search { get; init; }

    public IReadOnlyList<ClientRow> Clients { get; init; } = [];

    public int TotalClients { get; init; }
}

/// <summary>Dados para o componente de botões de status (confirmar, concluir, cancelar).</summary>
public sealed record StatusActionsModel(AppointmentListItem Item, DateTime Now, string ReturnUrl, bool Compact);
