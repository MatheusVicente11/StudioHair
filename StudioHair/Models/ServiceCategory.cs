using System.ComponentModel.DataAnnotations;

namespace StudioHair.Models;

/// <summary>
/// Categoria do serviço, usada nos filtros do catálogo.
/// </summary>
public enum ServiceCategory
{
    [Display(Name = "Cortes")]
    Corte = 0,

    [Display(Name = "Escovas e finalização")]
    Finalizacao = 1,

    [Display(Name = "Tratamentos")]
    Tratamento = 2,

    [Display(Name = "Coloração")]
    Coloracao = 3,

    [Display(Name = "Alisamentos e química")]
    Quimica = 4
}
