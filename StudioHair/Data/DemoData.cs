using StudioHair.Models;

namespace StudioHair.Data;

/// <summary>
/// Serviços demonstrativos cadastrados na primeira execução.
/// Os mesmos dados estão no script Scripts/01_populacao_servicos.sql.
/// </summary>
public static class DemoData
{
    public static IReadOnlyList<Service> Services(DateTime now) =>
    [
        new Service
        {
            Name = "Corte feminino",
            Description = "Corte personalizado de acordo com o formato do rosto e o estilo desejado, com lavagem e finalização leve.",
            Category = ServiceCategory.Corte,
            Price = 90.00m,
            DurationMinutes = 60,
            ImageUrl = "/images/servicos/corte-feminino.svg",
            IsActive = true,
            CreatedAt = now
        },
        new Service
        {
            Name = "Corte masculino",
            Description = "Corte clássico ou moderno na tesoura e na máquina, com acabamento na nuca e finalização com pomada.",
            Category = ServiceCategory.Corte,
            Price = 55.00m,
            DurationMinutes = 40,
            ImageUrl = "/images/servicos/corte-masculino.svg",
            IsActive = true,
            CreatedAt = now
        },
        new Service
        {
            Name = "Escova",
            Description = "Escova modeladora lisa ou com ondas, com protetor térmico para um brilho bonito e duradouro.",
            Category = ServiceCategory.Finalizacao,
            Price = 60.00m,
            DurationMinutes = 45,
            ImageUrl = "/images/servicos/escova.svg",
            IsActive = true,
            CreatedAt = now
        },
        new Service
        {
            Name = "Hidratação",
            Description = "Tratamento de reposição de água e nutrientes para fios ressecados, devolvendo maciez, leveza e brilho.",
            Category = ServiceCategory.Tratamento,
            Price = 85.00m,
            DurationMinutes = 60,
            ImageUrl = "/images/servicos/hidratacao.svg",
            IsActive = true,
            CreatedAt = now
        },
        new Service
        {
            Name = "Coloração",
            Description = "Coloração completa com produtos profissionais, cobertura de fios brancos e cuidado com a fibra capilar.",
            Category = ServiceCategory.Coloracao,
            Price = 180.00m,
            DurationMinutes = 120,
            ImageUrl = "/images/servicos/coloracao.svg",
            IsActive = true,
            CreatedAt = now
        },
        new Service
        {
            Name = "Progressiva",
            Description = "Alisamento progressivo que reduz o volume e o frizz, com resultado natural, alinhado e duradouro.",
            Category = ServiceCategory.Quimica,
            Price = 250.00m,
            DurationMinutes = 180,
            ImageUrl = "/images/servicos/progressiva.svg",
            IsActive = true,
            CreatedAt = now
        }
    ];
}
