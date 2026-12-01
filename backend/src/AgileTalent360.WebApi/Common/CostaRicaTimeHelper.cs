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
