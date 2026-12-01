namespace AgileTalent360.WebApi.Common;

public static class CostaRicaTimeHelper
{
    private static readonly Lazy<TimeZoneInfo> CostaRicaTimeZone = new(ResolveTimeZone);

    private static TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
        }
        catch (TimeZoneNotFoundException)
        {
            // Fallback para entornos Windows donde el identificador es distinto (UTC-6 sin horario de verano)
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");
            }
            catch
            {
                return TimeZoneInfo.CreateCustomTimeZone(
                    "America/Costa_Rica",
                    TimeSpan.FromHours(-6),
                    "Costa Rica Standard Time",
                    "Costa Rica Standard Time");
            }
        }
    }

    public static DateTime EnsureUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    public static DateTime? EnsureUtc(DateTime? value) =>
        value.HasValue ? EnsureUtc(value.Value) : null;

    public static DateTimeOffset ToCostaRicaTime(DateTime utcDateTime)
    {
        var normalizedUtc = EnsureUtc(utcDateTime);
        var crTime = TimeZoneInfo.ConvertTimeFromUtc(normalizedUtc, CostaRicaTimeZone.Value);
        return new DateTimeOffset(crTime, CostaRicaTimeZone.Value.GetUtcOffset(normalizedUtc));
    }

    public static string FormatCostaRicaIso(DateTime utcDateTime) =>
        ToCostaRicaTime(utcDateTime).ToString("yyyy-MM-ddTHH:mm:sszzz");

    public static DateTime FloorToMinuteUtc(DateTime value)
    {
        var utc = EnsureUtc(value);
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, 0, DateTimeKind.Utc);
    }

    public static string FormatCostaRicaNaturalSpanish(DateTime utcDateTime)
    {
        var cr = ToCostaRicaTime(utcDateTime);
        var monthAbbr = cr.Month switch
        {
            1 => "ene",
            2 => "feb",
            3 => "mar",
            4 => "abr",
            5 => "may",
            6 => "jun",
            7 => "jul",
            8 => "ago",
            9 => "sep",
            10 => "oct",
            11 => "nov",
            12 => "dic",
            _ => ""
        };

        var hour24 = cr.Hour;
        var period = hour24 >= 12 ? "p. m." : "a. m.";
        var hour12 = hour24 % 12;
        if (hour12 == 0) hour12 = 12;

        return $"{cr.Day} {monthAbbr} {cr.Year}, {hour12}:{cr.Minute:D2} {period}";
    }

    public static DateTime ConvertCostaRicaInputToUtc(DateTime input)
    {
        return input.Kind switch
        {
            DateTimeKind.Utc => input,
            DateTimeKind.Local => input.ToUniversalTime(),
            _ => TimeZoneInfo.ConvertTimeToUtc(input, CostaRicaTimeZone.Value)
        };
    }
}
