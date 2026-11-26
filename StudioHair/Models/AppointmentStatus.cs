using System.ComponentModel.DataAnnotations;

namespace StudioHair.Models;

/// <summary>
/// Situação de um agendamento. Armazenado como texto no banco para facilitar consultas.
/// </summary>
public enum AppointmentStatus
{
    [Display(Name = "Pendente")]
    Pendente = 0,

    [Display(Name = "Confirmado")]
    Confirmado = 1,

    [Display(Name = "Cancelado")]
    Cancelado = 2,

    [Display(Name = "Concluído")]
    Concluido = 3
}
