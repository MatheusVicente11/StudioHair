using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StudioHair.Configuration;
using StudioHair.Data;
using StudioHair.Models;
using StudioHair.Services;
using StudioHair.ViewModels;

namespace StudioHair.Controllers;

public class HomeController(
    ApplicationDbContext db,
    BusinessHours businessHours,
    IOptions<SalonOptions> salonOptions,
    ILogger<HomeController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        // "Mais procurados": serviços ativos com mais agendamentos não cancelados.
        var popular = await db.Services
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.Appointments.Count(a => a.Status != AppointmentStatus.Cancelado))
            .ThenBy(s => s.Name)
            .Take(3)
            .ToListAsync();

        var model = new HomeViewModel
        {
            PopularServices = popular,
            OpeningHours = businessHours.GetSummaryLines(),
            Contact = salonOptions.Value.Contact,
            ActiveServicesCount = await db.Services.CountAsync(s => s.IsActive),
            CancellationMinHours = businessHours.CancellationMinHours
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (feature?.Error is not null)
        {
            logger.LogError(feature.Error, "Erro não tratado em {Path}.", feature.Path);
        }

        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpStatus(int code)
    {
        var model = code switch
        {
            404 => new ErrorViewModel
            {
                StatusCode = 404,
                Title = "Página não encontrada",
                Message = "O endereço acessado não existe ou o registro não foi encontrado."
            },
            403 => new ErrorViewModel
            {
                StatusCode = 403,
                Title = "Acesso negado",
                Message = "Você não possui permissão para acessar esta página."
            },
            400 => new ErrorViewModel
            {
                StatusCode = 400,
                Title = "Requisição inválida",
                Message = "Não foi possível processar a solicitação. Atualize a página e tente novamente."
            },
            _ => new ErrorViewModel
            {
                StatusCode = code,
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            }
        };

        Response.StatusCode = code;
        return View("Error", model);
    }
}
