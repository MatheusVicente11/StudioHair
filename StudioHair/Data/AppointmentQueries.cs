using StudioHair.Models;
using StudioHair.ViewModels;

namespace StudioHair.Data;

/// <summary>
/// Projeções reutilizáveis de consultas de agendamentos (traduzidas para SQL pelo EF Core).
/// </summary>
public static class AppointmentQueries
{
    public static IQueryable<AppointmentListItem> ProjectToListItem(this IQueryable<Appointment> query) =>
        query.Select(a => new AppointmentListItem
        {
            Id = a.Id,
            ServiceId = a.ServiceId,
            ServiceName = a.Service!.Name,
            ServiceImageUrl = a.Service.ImageUrl,
            Start = a.AppointmentDate,
            End = a.EndDate,
            DurationMinutes = a.DurationMinutes,
            Price = a.PriceAtBooking,
            Status = a.Status,
            Notes = a.Notes,
            CreatedAt = a.CreatedAt,
            UpdatedAt = a.UpdatedAt,
            CancelledAt = a.CancelledAt,
            ClientId = a.UserId,
            ClientName = a.User!.Name,
            ClientEmail = a.User.Email,
            ClientPhone = a.User.PhoneNumber,
            CurrentServicePrice = a.Service.Price
        });
}
