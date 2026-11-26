using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using StudioHair.Models;

namespace StudioHair.ViewModels;

/// <summary>Catálogo público de serviços com busca e filtros.</summary>
public sealed class ServiceCatalogViewModel
{
    public string? Search { get; init; }

    public ServiceCategory? Category { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    public string Sort { get; init; } = "nome";

    public IReadOnlyList<Service> Services { get; init; } = [];

    public IReadOnlyList<ServiceCategory> AvailableCategories { get; init; } = [];

    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(Search) || Category.HasValue || MinPrice.HasValue || MaxPrice.HasValue;
}

/// <summary>Detalhes públicos de um serviço.</summary>
public sealed class ServiceDetailsViewModel
{
    public required Service Service { get; init; }

    public IReadOnlyList<Service> Related { get; init; } = [];
}

/// <summary>Formulário de cadastro/edição de serviço (área administrativa).</summary>
public sealed class ServiceFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Informe o nome do serviço.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
    [Display(Name = "Nome")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a descrição do serviço.")]
    [StringLength(600, MinimumLength = 10, ErrorMessage = "A descrição deve ter entre {2} e {1} caracteres.")]
    [Display(Name = "Descrição")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecione a categoria.")]
    [Display(Name = "Categoria")]
    public ServiceCategory? Category { get; set; }

    [Required(ErrorMessage = "Informe o preço.")]
    [Range(0.01, 99999.99, ErrorMessage = "O preço deve ser maior que zero (máximo de R$ 99.999,99).")]
    [Display(Name = "Preço (R$)")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Informe a duração.")]
    [Range(5, 600, ErrorMessage = "A duração deve ser maior que zero (entre 5 e 600 minutos).")]
    [Display(Name = "Duração (minutos)")]
    public int? DurationMinutes { get; set; }

    [Display(Name = "Disponível para novos agendamentos")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Imagem da galeria")]
    public string? GalleryImage { get; set; }

    [Display(Name = "Enviar nova imagem")]
    public IFormFile? ImageFile { get; set; }

    [Display(Name = "Remover imagem")]
    public bool RemoveImage { get; set; }

    [BindNever]
    public string? CurrentImageUrl { get; set; }

    [BindNever]
    public IReadOnlyList<string> GalleryOptions { get; set; } = [];

    [BindNever]
    public int LinkedAppointments { get; set; }

    [BindNever]
    public decimal? CurrentPrice { get; set; }

    [BindNever]
    public int? CurrentDuration { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Price is decimal price && decimal.Round(price, 2) != price)
        {
            yield return new ValidationResult("Use no máximo duas casas decimais no preço.", [nameof(Price)]);
        }
    }
}

/// <summary>Linha da listagem administrativa de serviços.</summary>
public sealed record AdminServiceRow(
    int Id,
    string Name,
    ServiceCategory Category,
    decimal Price,
    int DurationMinutes,
    string? ImageUrl,
    bool IsActive,
    int AppointmentsCount,
    int UpcomingCount);

public sealed class AdminServiceIndexViewModel
{
    public string? Search { get; init; }

    public string? Situation { get; init; }

    public IReadOnlyList<AdminServiceRow> Services { get; init; } = [];
}

public sealed class AdminServiceDetailsViewModel
{
    public required Service Service { get; init; }

    public int TotalAppointments { get; init; }

    public int ActiveAppointments { get; init; }

    public decimal CompletedRevenue { get; init; }

    public IReadOnlyList<AppointmentListItem> RecentAppointments { get; init; } = [];
}

public sealed class ServiceDeleteViewModel
{
    public required Service Service { get; init; }

    public int LinkedAppointments { get; init; }
}
