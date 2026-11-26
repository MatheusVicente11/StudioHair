using Microsoft.Extensions.Options;
using StudioHair.Configuration;

namespace StudioHair.Services;

/// <summary>
/// Relógio do salão: devolve a data/hora atual no fuso horário configurado,
/// independentemente do fuso do servidor.
/// </summary>
public interface ISalonClock
{
    DateTime Now { get; }

    DateOnly Today { get; }
}

public sealed class SalonClock : ISalonClock
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public SalonClock(TimeProvider timeProvider, IOptions<SalonOptions> options, ILogger<SalonClock> logger)
    {
        _timeProvider = timeProvider;
        _timeZone = ResolveTimeZone(options.Value.TimeZoneId, logger);
    }

    public DateTime Now
    {
        get
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(_timeProvider.GetUtcNow().UtcDateTime, _timeZone);
            // Remove segundos e frações para comparações previsíveis com os horários da agenda.
            return new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0, DateTimeKind.Unspecified);
        }
    }

    public DateOnly Today => DateOnly.FromDateTime(Now);

    private static TimeZoneInfo ResolveTimeZone(string? id, ILogger logger)
    {
        // Tenta o identificador configurado e, em seguida, o equivalente do Windows.
        foreach (var candidate in new[] { id, "America/Sao_Paulo", "E. South America Standard Time" })
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(candidate);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                logger.LogDebug("Fuso horário {TimeZone} não encontrado.", candidate);
            }
        }

        logger.LogWarning("Fuso horário configurado não encontrado. Usando o fuso local do servidor.");
        return TimeZoneInfo.Local;
    }
}
