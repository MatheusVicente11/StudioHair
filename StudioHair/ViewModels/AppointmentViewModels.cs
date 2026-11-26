using System.ComponentModel.DataAnnotations;
using StudioHair.Models;
using StudioHair.Services;

namespace StudioHair.ViewModels;

/// <summary>Item de agendamento usado nas listagens (cliente e administração).</summary>
public sealed class AppointmentListItem
{
    public int Id { get; init; }

    public int ServiceId { get; init; }

    public string ServiceName { get; init; } = string.Empty;

    public string? ServiceImageUrl { get; init; }

    public DateTime Start { get; init; }

    public DateTime End { get; init; }

    public int DurationMinutes { get; init; }

    public decimal Price { get; init; }

    public AppointmentStatus Status { get; init; }

    public string? Notes { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public DateTime? CancelledAt { get; init; }

    public string ClientId { get; init; } = string.Empty;

    public string ClientName { get; init; } = string.Empty;

    public string? ClientEmail { get; init; }

    public string? ClientPhone { get; init; }

    /// <summary>Preço atual do serviço (apenas para comparar com o valor preservado).</summary>
    public decimal CurrentServicePrice { get; init; }

    public bool CanCancel { get; set; }

    public string? CancelBlockedReason { get; set; }
}

/// <summary>Tela "Meus agendamentos".</summary>
public sealed class MyAppointmentsViewModel
{
    public IReadOnlyList<AppointmentListItem> Upcoming { get; init; } = [];

    public IReadOnlyList<AppointmentListItem> History { get; init; } = [];

    public AppointmentStatus? StatusFilter { get; init; }

    public int? HighlightId { get; init; }

    public int CancellationMinHours { get; init; }
}

/// <summary>Passo 1 — escolha do serviço.</summary>
public sealed class ChooseServiceViewModel
{
    public IReadOnlyList<Service> Services { get; init; } = [];
}

/// <summary>Passo 2 — escolha da data e do horário.</summary>
public sealed class BookingScheduleViewModel
{
    public required Service Service { get; init; }

    public DateOnly SelectedDate { get; init; }

    public DateOnly MinDate { get; init; }

    public DateOnly MaxDate { get; init; }

    public OpeningWindow? Window { get; init; }

    public IReadOnlyList<TimeSlot> Slots { get; init; } = [];

    public IReadOnlyList<DayAvailability> NextDays { get; init; } = [];

    public string? DateMessage { get; init; }

    public int AvailableCount => Slots.Count(s => s.IsAvailable);
}

/// <summary>Passo 3 — confirmação dos dados antes de reservar.</summary>
public sealed class BookingConfirmViewModel
{
    public required Service Service { get; init; }

    public DateTime Start { get; init; }

    public DateTime End { get; init; }

    public int CancellationMinHours { get; init; }

    public string? Notes { get; init; }
}

/// <summary>Dados enviados ao confirmar a reserva. Preço, duração e término NÃO vêm do formulário.</summary>
public sealed class BookingInputModel
{
    [Required(ErrorMessage = "Selecione um serviço.")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Selecione a data.")]
    public string? Date { get; set; }

    [Required(ErrorMessage = "Selecione o horário.")]
    public string? Time { get; set; }

    [StringLength(300, ErrorMessage = "As observações podem ter no máximo {1} caracteres.")]
    [Display(Name = "Observações")]
    public string? Notes { get; set; }
}

/// <summary>Detalhes de um agendamento.</summary>
public sealed class AppointmentDetailsViewModel
{
    public required AppointmentListItem Appointment { get; init; }

    public IReadOnlyList<AppointmentStatus> AllowedTransitions { get; init; } = [];

    public bool CanComplete { get; init; }

    public bool IsAdminView { get; init; }
}
