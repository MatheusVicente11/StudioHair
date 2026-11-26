using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudioHair.Models;

namespace StudioHair.Data;

/// <summary>
/// Contexto do Entity Framework Core com as tabelas do Identity e do domínio do salão.
/// </summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Service> Services => Set<Service>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(u => u.Name).IsRequired().HasMaxLength(100);
        });

        builder.Entity<Service>(service =>
        {
            service.ToTable("Services", table =>
            {
                table.HasCheckConstraint("CK_Services_Price_Positive", "[Price] > 0");
                table.HasCheckConstraint("CK_Services_DurationMinutes_Positive", "[DurationMinutes] > 0");
            });

            service.Property(s => s.Name).IsRequired().HasMaxLength(100);
            service.HasIndex(s => s.Name).IsUnique();
            service.Property(s => s.Description).IsRequired().HasMaxLength(600);
            service.Property(s => s.Category).HasConversion<string>().HasMaxLength(30);
            service.Property(s => s.Price).HasPrecision(10, 2);
            service.Property(s => s.ImageUrl).HasMaxLength(300);
            service.HasIndex(s => s.IsActive);
        });

        builder.Entity<Appointment>(appointment =>
        {
            appointment.ToTable("Appointments", table =>
            {
                table.HasCheckConstraint("CK_Appointments_EndAfterStart", "[EndDate] > [AppointmentDate]");
                table.HasCheckConstraint("CK_Appointments_PriceAtBooking_Positive", "[PriceAtBooking] > 0");
                table.HasCheckConstraint("CK_Appointments_DurationMinutes_Positive", "[DurationMinutes] > 0");
            });

            appointment.Property(a => a.PriceAtBooking).HasPrecision(10, 2);
            appointment.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            appointment.Property(a => a.Notes).HasMaxLength(300);
            appointment.Property(a => a.RowVersion).IsRowVersion();

            // Índices para a verificação de sobreposição de horários e para os filtros.
            appointment.HasIndex(a => new { a.AppointmentDate, a.EndDate });
            appointment.HasIndex(a => a.Status);

            // Restrict: não permite apagar clientes ou serviços que possuem histórico de agendamentos.
            appointment.HasOne(a => a.User)
                .WithMany(u => u.Appointments)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            appointment.HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
