using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudioHair.Data;
using StudioHair.Models;
using StudioHair.ViewModels;

namespace StudioHair.Controllers;

/// <summary>
/// Catálogo público de serviços (busca pelo nome, filtro por categoria e faixa de preço).
/// </summary>
[Route("servicos")]
public class ServicesController(ApplicationDbContext db) : Controller
{
    private const string AccentInsensitiveCollation = "Latin1_General_CI_AI";

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery(Name = "busca")] string? search,
        [FromQuery(Name = "categoria")] ServiceCategory? category,
        [FromQuery(Name = "precoMin")] decimal? minPrice,
        [FromQuery(Name = "precoMax")] decimal? maxPrice,
        [FromQuery(Name = "ordem")] string? sort)
    {
        // Apenas serviços ativos aparecem no catálogo.
        var query = db.Services.AsNoTracking().Where(s => s.IsActive);

        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var term = search;
            query = query.Where(s =>
                EF.Functions.Collate(s.Name, AccentInsensitiveCollation).Contains(term) ||
                EF.Functions.Collate(s.Description, AccentInsensitiveCollation).Contains(term));
        }

        if (category.HasValue)
        {
            query = query.Where(s => s.Category == category.Value);
        }

        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
        {
            (minPrice, maxPrice) = (maxPrice, minPrice);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(s => s.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(s => s.Price <= maxPrice.Value);
        }

        sort = sort is "preco_asc" or "preco_desc" or "duracao" ? sort : "nome";
        query = sort switch
        {
            "preco_asc" => query.OrderBy(s => s.Price).ThenBy(s => s.Name),
            "preco_desc" => query.OrderByDescending(s => s.Price).ThenBy(s => s.Name),
            "duracao" => query.OrderBy(s => s.DurationMinutes).ThenBy(s => s.Name),
            _ => query.OrderBy(s => s.Name)
        };

        var categories = await db.Services.AsNoTracking()
            .Where(s => s.IsActive)
            .Select(s => s.Category)
            .Distinct()
            .ToListAsync();

        var model = new ServiceCatalogViewModel
        {
            Search = search,
            Category = category,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            Sort = sort,
            Services = await query.ToListAsync(),
            AvailableCategories = categories.OrderBy(c => c).ToList()
        };

        return View(model);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return NotFound();
        }

        var related = await db.Services.AsNoTracking()
            .Where(s => s.IsActive && s.Id != id)
            .OrderBy(s => s.Category == service.Category ? 0 : 1)
            .ThenBy(s => s.Name)
            .Take(3)
            .ToListAsync();

        return View(new ServiceDetailsViewModel { Service = service, Related = related });
    }
}
