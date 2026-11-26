using System.Globalization;
using Microsoft.Extensions.Options;
using StudioHair.Configuration;
using StudioHair.Models;

namespace StudioHair.Services;

/// <summary>Janela de funcionamento de um dia (abertura e fechamento).</summary>
public readonly record struct OpeningWindow(TimeOnly Open, TimeOnly Close);

/// <summary>
/// Horário de funcionamento centralizado (REGRA 4), montado a partir da seção "Salon" do appsettings.json.
/// </summary>
public sealed class BusinessHours
{
    private static readonly DayOfWeek[] WeekOrder =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    private static readonly string[] DayNames =
        ["Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado"];

    private readonly Dictionary<DayOfWeek, OpeningWindow> _windows = new();

    public BusinessHours(IOptions<SalonOptions> options)
    {
        var salon = options.Value;

        if (salon.SlotIntervalMinutes is < 5 or > 120)
        {
            throw new InvalidOperationException("Salon:SlotIntervalMinutes deve estar entre 5 e 120 minutos.");
        }

        if (salon.InitialStatus is not (AppointmentStatus.Pendente or AppointmentStatus.Confirmado))
        {
            throw new InvalidOperationException("Salon:InitialStatus deve ser Pendente ou Confirmado.");
        }

        var entries = salon.OpeningHours.Count > 0 ? salon.OpeningHours : DefaultOpeningHours();
        foreach (var entry in entries)
        {
            if (!TryParseTime(entry.Open, out var open) || !TryParseTime(entry.Close, out var close) || close <= open)
            {
                throw new InvalidOperationException(
                    $"Horário de funcionamento inválido para {entry.Day}: '{entry.Open}' até '{entry.Close}'. Use o formato HH:mm.");
            }

            _windows[entry.Day] = new OpeningWindow(open, close);
        }

        SlotIntervalMinutes = salon.SlotIntervalMinutes;
        CancellationMinHours = Math.Max(0, salon.CancellationMinHours);
        MaxDaysInAdvance = Math.Max(1, salon.MaxDaysInAdvance);
        InitialStatus = salon.InitialStatus;
    }

    public int SlotIntervalMinutes { get; }

    public int CancellationMinHours { get; }

    public int MaxDaysInAdvance { get; }

    public AppointmentStatus InitialStatus { get; }

    /// <summary>Retorna a janela de funcionamento da data, ou null quando o salão está fechado.</summary>
    public OpeningWindow? GetWindow(DateOnly date) =>
        _windows.TryGetValue(date.DayOfWeek, out var window) ? window : null;

    public bool IsOpenOn(DateOnly date) => _windows.ContainsKey(date.DayOfWeek);

    public static string GetDayName(DayOfWeek day) => DayNames[(int)day];

    /// <summary>Resumo legível, agrupando dias consecutivos com o mesmo horário. Ex.: "Segunda a sexta: 09:00 às 18:00".</summary>
    public IReadOnlyList<string> GetSummaryLines()
    {
        var lines = new List<string>();
        var index = 0;
        while (index < WeekOrder.Length)
        {
            var first = WeekOrder[index];
            var window = _windows.TryGetValue(first, out var w) ? w : (OpeningWindow?)null;
            var last = index;
            while (last + 1 < WeekOrder.Length && Equals(GetWindowByDay(WeekOrder[last + 1]), window))
            {
                last++;
            }

            var label = last == index
                ? GetDayName(first)
                : last == index + 1
                    ? $"{GetDayName(first)} e {GetDayName(WeekOrder[last]).ToLowerInvariant()}"
                    : $"{GetDayName(first)} a {GetDayName(WeekOrder[last]).ToLowerInvariant()}";

            lines.Add(window is { } open
                ? $"{label}: {open.Open:HH:mm} às {open.Close:HH:mm}"
                : $"{label}: fechado");

            index = last + 1;
        }

        return lines;
    }

    private OpeningWindow? GetWindowByDay(DayOfWeek day) =>
        _windows.TryGetValue(day, out var w) ? w : null;

    private static bool TryParseTime(string? value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    private static List<OpeningHoursOptions> DefaultOpeningHours() =>
    [
        new() { Day = DayOfWeek.Monday, Open = "09:00", Close = "18:00" },
        new() { Day = DayOfWeek.Tuesday, Open = "09:00", Close = "18:00" },
        new() { Day = DayOfWeek.Wednesday, Open = "09:00", Close = "18:00" },
        new() { Day = DayOfWeek.Thursday, Open = "09:00", Close = "18:00" },
        new() { Day = DayOfWeek.Friday, Open = "09:00", Close = "18:00" },
        new() { Day = DayOfWeek.Saturday, Open = "09:00", Close = "16:00" }
    ];
}
