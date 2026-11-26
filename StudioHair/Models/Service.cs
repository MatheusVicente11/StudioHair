using System.ComponentModel.DataAnnotations;

namespace StudioHair.Models;

/// <summary>
/// Serviço oferecido pelo salão (corte, escova, coloração...).
/// </summary>
public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe o nome do serviço.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
    [Display(Name = "Nome")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a descrição do serviço.")]
    [StringLength(600, MinimumLength = 10, ErrorMessage = "A descrição deve ter entre {2} e {1} caracteres.")]
    [Display(Name = "Descrição")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Categoria")]
    public ServiceCategory Category { get; set; }

    [Range(0.01, 99999.99, ErrorMessage = "O preço deve ser maior que zero.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Preço")]
    public decimal Price { get; set; }

    [Range(5, 600, ErrorMessage = "A duração deve ser maior que zero (entre 5 e 600 minutos).")]
    [Display(Name = "Duração (minutos)")]
    public int DurationMinutes { get; set; }

    [StringLength(300)]
    [Display(Name = "Imagem")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Disponível para agendamento")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Cadastrado em")]
    public DateTime CreatedAt { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
