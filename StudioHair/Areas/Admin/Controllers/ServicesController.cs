using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudioHair.Data;
using StudioHair.Infrastructure;
using StudioHair.Models;
using StudioHair.Services;
using StudioHair.ViewModels;

namespace StudioHair.Areas.Admin.Controllers;

/// <summary>
/// CRUD de serviços (somente administradores).
/// Serviços com agendamentos vinculados não podem ser excluídos — apenas desativados.
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
[Route("admin/servicos")]
public class ServicesController(
    ApplicationDbContext db,
    IImageStorageService images,
    ISalonClock clock,
    ILogger<ServicesController> logger) : Controller
{
    private const string AccentInsensitiveCollation = "Latin1_General_CI_AI";

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery(Name = "busca")] string? search, [FromQuery(Name = "situacao")] string? situation)
    {
        var now = clock.Now;
        var query = db.Services.AsNoTracking();

        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var term = search;
            query = query.Where(s => EF.Functions.Collate(s.Name, AccentInsensitiveCollation).Contains(term));
        }

        query = situation switch
        {
            "ativos" => query.Where(s => s.IsActive),
            "inativos" => query.Where(s => !s.IsActive),
            _ => query
        };

        var rows = await query
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Name)
            .Select(s => new AdminServiceRow(
                s.Id,
                s.Name,
                s.Category,
                s.Price,
                s.DurationMinutes,
                s.ImageUrl,
                s.IsActive,
                s.Appointments.Count(),
                s.Appointments.Count(a => a.AppointmentDate >= now &&
                                          (a.Status == AppointmentStatus.Pendente || a.Status == AppointmentStatus.Confirmado))))
            .ToListAsync();

        return View(new AdminServiceIndexViewModel { Search = search, Situation = situation, Services = rows });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return NotFound();
        }

        var appointmentsQuery = db.Appointments.AsNoTracking().Where(a => a.ServiceId == id);

        var model = new AdminServiceDetailsViewModel
        {
            Service = service,
            TotalAppointments = await appointmentsQuery.CountAsync(),
            ActiveAppointments = await appointmentsQuery.CountAsync(a =>
                a.Status == AppointmentStatus.Pendente || a.Status == AppointmentStatus.Confirmado),
            CompletedRevenue = await appointmentsQuery
                .Where(a => a.Status == AppointmentStatus.Concluido)
                .SumAsync(a => (decimal?)a.PriceAtBooking) ?? 0m,
            RecentAppointments = await appointmentsQuery
                .OrderByDescending(a => a.AppointmentDate)
                .Take(10)
                .ProjectToListItem()
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet("novo")]
    public IActionResult Create()
    {
        var model = new ServiceFormViewModel { IsActive = true };
        PrepareForm(model);
        return View(model);
    }

    [HttpPost("novo")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        await ValidateUniqueNameAsync(model);
        ValidateGalleryChoice(model);

        if (!ModelState.IsValid)
        {
            PrepareForm(model);
            return View(model);
        }

        string? imageUrl = string.IsNullOrWhiteSpace(model.GalleryImage) ? null : model.GalleryImage;
        if (model.ImageFile is { Length: > 0 })
        {
            var upload = await images.SaveServiceImageAsync(model.ImageFile);
            if (!upload.Succeeded)
            {
                ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage!);
                PrepareForm(model);
                return View(model);
            }

            imageUrl = upload.Value;
        }

        var service = new Service
        {
            Name = model.Name.Trim(),
            Description = model.Description.Trim(),
            Category = model.Category!.Value,
            Price = model.Price!.Value,
            DurationMinutes = model.DurationMinutes!.Value,
            ImageUrl = imageUrl,
            IsActive = model.IsActive,
            CreatedAt = clock.Now
        };

        db.Services.Add(service);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Erro ao cadastrar o serviço {Name}.", service.Name);
            images.DeleteIfUploaded(imageUrl);
            ModelState.AddModelError(string.Empty, "Não foi possível salvar o serviço. Verifique os dados e tente novamente.");
            PrepareForm(model);
            return View(model);
        }

        TempData["Success"] = $"Serviço \"{service.Name}\" cadastrado com sucesso.";
        return RedirectToAction(nameof(Details), new { id = service.Id });
    }

    [HttpGet("{id:int}/editar")]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return NotFound();
        }

        var model = new ServiceFormViewModel
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            Category = service.Category,
            Price = service.Price,
            DurationMinutes = service.DurationMinutes,
            IsActive = service.IsActive
        };

        await PrepareEditFormAsync(model, service);
        return View(model);
    }

    [HttpPost("{id:int}/editar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, ServiceFormViewModel model)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return NotFound();
        }

        model.Id = id; // o Id da rota prevalece sobre qualquer valor enviado no formulário
        await ValidateUniqueNameAsync(model);
        ValidateGalleryChoice(model);

        if (!ModelState.IsValid)
        {
            await PrepareEditFormAsync(model, service);
            return View(model);
        }

        var previousImage = service.ImageUrl;
        var newImage = previousImage;

        if (model.ImageFile is { Length: > 0 })
        {
            var upload = await images.SaveServiceImageAsync(model.ImageFile);
            if (!upload.Succeeded)
            {
                ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage!);
                await PrepareEditFormAsync(model, service);
                return View(model);
            }

            newImage = upload.Value;
        }
        else if (!string.IsNullOrWhiteSpace(model.GalleryImage))
        {
            newImage = model.GalleryImage;
        }
        else if (model.RemoveImage)
        {
            newImage = null;
        }

        var priceChanged = service.Price != model.Price!.Value;
        var durationChanged = service.DurationMinutes != model.DurationMinutes!.Value;

        // Alterações de preço/duração valem apenas para NOVOS agendamentos (REGRA 3):
        // os agendamentos existentes guardam PriceAtBooking e DurationMinutes próprios.
        service.Name = model.Name.Trim();
        service.Description = model.Description.Trim();
        service.Category = model.Category!.Value;
        service.Price = model.Price.Value;
        service.DurationMinutes = model.DurationMinutes.Value;
        service.IsActive = model.IsActive;
        service.ImageUrl = newImage;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Erro ao atualizar o serviço {Id}.", id);
            if (newImage != previousImage)
            {
                images.DeleteIfUploaded(newImage);
            }

            ModelState.AddModelError(string.Empty, "Não foi possível salvar as alterações. Tente novamente.");
            await PrepareEditFormAsync(model, service);
            return View(model);
        }

        if (newImage != previousImage)
        {
            images.DeleteIfUploaded(previousImage);
        }

        var message = $"Serviço \"{service.Name}\" atualizado com sucesso.";
        if (priceChanged || durationChanged)
        {
            message += " O novo preço/duração vale apenas para os próximos agendamentos; as reservas já feitas mantêm os valores originais.";
        }

        TempData["Success"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/alternar-status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive([FromRoute] int id, string? returnUrl)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return NotFound();
        }

        service.IsActive = !service.IsActive;
        await db.SaveChangesAsync();

        TempData["Success"] = service.IsActive
            ? $"Serviço \"{service.Name}\" ativado. Ele voltou a aceitar agendamentos."
            : $"Serviço \"{service.Name}\" desativado. Ele não aceita novos agendamentos, mas o histórico foi mantido.";

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:int}/excluir")]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return NotFound();
        }

        var linked = await db.Appointments.CountAsync(a => a.ServiceId == id);
        return View(new ServiceDeleteViewModel { Service = service, LinkedAppointments = linked });
    }

    [HttpPost("{id:int}/excluir")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return NotFound();
        }

        var linked = await db.Appointments.CountAsync(a => a.ServiceId == id);
        if (linked > 0)
        {
            TempData["Error"] =
                $"O serviço \"{service.Name}\" possui {linked} agendamento(s) vinculado(s) e não pode ser excluído para não perder o histórico. " +
                "Desative-o para impedir novos agendamentos.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        var imageUrl = service.ImageUrl;
        db.Services.Remove(service);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Erro ao excluir o serviço {Id}.", id);
            TempData["Error"] = "Não foi possível excluir o serviço porque ele está vinculado a outros registros. Desative-o.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        images.DeleteIfUploaded(imageUrl);
        TempData["Success"] = $"Serviço \"{service.Name}\" excluído com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUniqueNameAsync(ServiceFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            return;
        }

        var name = model.Name.Trim();
        var exists = await db.Services.AnyAsync(s => s.Name == name && (model.Id == null || s.Id != model.Id));
        if (exists)
        {
            ModelState.AddModelError(nameof(model.Name), "Já existe um serviço com este nome.");
        }
    }

    private void ValidateGalleryChoice(ServiceFormViewModel model)
    {
        // Somente imagens da galeria local são aceitas (evita URLs arbitrárias enviadas pelo formulário).
        if (!string.IsNullOrWhiteSpace(model.GalleryImage) && !images.IsGalleryImage(model.GalleryImage))
        {
            ModelState.AddModelError(nameof(model.GalleryImage), "Selecione uma imagem válida da galeria.");
        }
    }

    private void PrepareForm(ServiceFormViewModel model)
    {
        model.GalleryOptions = images.GetGalleryImages();
    }

    private async Task PrepareEditFormAsync(ServiceFormViewModel model, Service service)
    {
        model.GalleryOptions = images.GetGalleryImages();
        model.CurrentImageUrl = service.ImageUrl;
        model.CurrentPrice = service.Price;
        model.CurrentDuration = service.DurationMinutes;
        model.LinkedAppointments = await db.Appointments.CountAsync(a => a.ServiceId == service.Id);
    }
}
