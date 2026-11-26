using StudioHair.Models;

namespace StudioHair.Configuration;

/// <summary>
/// Configurações centralizadas do salão (seção "Salon" do appsettings.json).
/// </summary>
public sealed class SalonOptions
{
    public const string SectionName = "Salon";

    public string Name { get; set; } = "StudioHair";

    /// <summary>Fuso horário do salão (IANA ou Windows). Ex.: America/Sao_Paulo.</summary>
    public string TimeZoneId { get; set; } = "America/Sao_Paulo";

    /// <summary>Intervalo, em minutos, entre os horários oferecidos ao cliente.</summary>
    public int SlotIntervalMinutes { get; set; } = 15;

    /// <summary>Antecedência mínima, em horas, para o cliente cancelar um agendamento.</summary>
    public int CancellationMinHours { get; set; } = 2;

    /// <summary>Quantos dias à frente o cliente pode agendar.</summary>
    public int MaxDaysInAdvance { get; set; } = 60;

    /// <summary>Status inicial de uma nova reserva (Pendente ou Confirmado).</summary>
    public AppointmentStatus InitialStatus { get; set; } = AppointmentStatus.Pendente;

    /// <summary>Dias de funcionamento. Dias ausentes da lista são considerados fechados.</summary>
    public List<OpeningHoursOptions> OpeningHours { get; set; } = [];

    public ContactOptions Contact { get; set; } = new();
}

public sealed class OpeningHoursOptions
{
    public DayOfWeek Day { get; set; }

    /// <summary>Horário de abertura no formato HH:mm.</summary>
    public string Open { get; set; } = string.Empty;

    /// <summary>Horário de fechamento no formato HH:mm.</summary>
    public string Close { get; set; } = string.Empty;
}

public sealed class ContactOptions
{
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string WhatsApp { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Instagram { get; set; } = string.Empty;
}
