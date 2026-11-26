using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace StudioHair.Infrastructure;

/// <summary>
/// Formatação padronizada (pt-BR) para valores monetários, datas e durações.
/// </summary>
public static class DisplayFormat
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("pt-BR");

    public static string Money(decimal value) => value.ToString("C", Culture);

    public static string Duration(int minutes)
    {
        if (minutes < 60)
        {
            return $"{minutes} min";
        }

        var hours = minutes / 60;
        var rest = minutes % 60;
        return rest == 0 ? $"{hours}h" : $"{hours}h{rest:00}";
    }

    public static string Time(DateTime value) => value.ToString("HH:mm", Culture);

    public static string ShortDate(DateTime value) => value.ToString("dd/MM/yyyy", Culture);

    public static string ShortDate(DateOnly value) => value.ToString("dd/MM/yyyy", Culture);

    public static string DateTimeShort(DateTime value) => value.ToString("dd/MM/yyyy 'às' HH:mm", Culture);

    public static string LongDate(DateTime value) => Capitalize(value.ToString("dddd, dd 'de' MMMM 'de' yyyy", Culture));

    public static string LongDate(DateOnly value) => LongDate(value.ToDateTime(TimeOnly.MinValue));

    public static string WeekdayShort(DateOnly value) => Capitalize(value.ToString("ddd", Culture).TrimEnd('.'));

    public static string DayMonth(DateOnly value) => value.ToString("dd/MM", Culture);

    public static string IsoDate(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string IsoDate(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string IsoTime(DateTime value) => value.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static bool TryParseIsoDate(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public static bool TryParseIsoTime(string? value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    public const string ServicePlaceholderImage = "/images/placeholder-servico.svg";

    /// <summary>URL da imagem do serviço ou a ilustração padrão, evitando imagens quebradas.</summary>
    public static string ServiceImage(string? imageUrl) =>
        string.IsNullOrWhiteSpace(imageUrl) ? ServicePlaceholderImage : imageUrl;

    public static string Capitalize(string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToUpper(value[0], Culture) + value[1..];
}

public static class EnumExtensions
{
    /// <summary>Retorna o texto do atributo [Display(Name = ...)] do valor do enum.</summary>
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }
}
