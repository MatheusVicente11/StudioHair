using System.ComponentModel.DataAnnotations;

namespace StudioHair.Models;

/// <summary>
/// Reserva de um horário feita por um cliente.
/// Preço e duração são copiados do serviço no momento da reserva (histórico preservado).
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    /// <summary>Data e horário de início.</summary>
    [Display(Name = "Início")]
    public DateTime AppointmentDate { get; set; }

    /// <summary>Data e horário previsto de término (AppointmentDate + DurationMinutes).</summary>
    [Display(Name = "Término previsto")]
    public DateTime EndDate { get; set; }

    /// <summary>Duração do serviço utilizada no momento da reserva.</summary>
    [Display(Name = "Duração (minutos)")]
    public int DurationMinutes { get; set; }

    /// <summary>Preço do serviço no momento da reserva.</summary>
    [Display(Name = "Valor")]
    [DataType(DataType.Currency)]
    public decimal PriceAtBooking { get; set; }

    [Display(Name = "Situação")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pendente;

    [StringLength(300, ErrorMessage = "As observações podem ter no máximo {1} caracteres.")]
    [Display(Name = "Observações")]
    public string? Notes { get; set; }

    [Display(Name = "Reservado em")]
    public DateTime CreatedAt { get; set; }

    [Display(Name = "Atualizado em")]
    public DateTime? UpdatedAt { get; set; }

    [Display(Name = "Cancelado em")]
    public DateTime? CancelledAt { get; set; }

    /// <summary>Token de concorrência otimista (rowversion do SQL Server).</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }

    public int ServiceId { get; set; }

    public Service? Service { get; set; }
}
