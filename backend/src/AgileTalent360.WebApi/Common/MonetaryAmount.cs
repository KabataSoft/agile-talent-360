namespace AgileTalent360.WebApi.Common;

/// <summary>
/// Representa un importe monetario con su moneda (CRC predeterminada o USD).
/// Prohíbe explícitamente sumar monedas distintas sin conversión explícita.
/// </summary>
public readonly record struct MonetaryAmount
{
    public decimal Amount { get; }
    public string Currency { get; }

    public MonetaryAmount(decimal amount, string? currency = null)
    {
        var normalizedCurrency = string.IsNullOrWhiteSpace(currency)
            ? CurrencyCodes.Default
            : currency.Trim().ToUpperInvariant();

        if (!CurrencyCodes.IsValid(normalizedCurrency))
        {
            throw new ArgumentException(
                $"Moneda '{currency}' no soportada. Únicamente se permiten CRC y USD.",
                nameof(currency));
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = normalizedCurrency;
    }

    public static MonetaryAmount Zero(string currency = CurrencyCodes.Default) => new(0m, currency);

    public MonetaryAmount Add(MonetaryAmount other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"No es permitido sumar importes de monedas distintas ({Currency} y {other.Currency}) sin una conversión explícita.");
        }

        return new MonetaryAmount(Amount + other.Amount, Currency);
    }

    public MonetaryAmount ConvertTo(string targetCurrency, decimal explicitExchangeRate)
    {
        if (explicitExchangeRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(explicitExchangeRate), "El tipo de cambio debe ser mayor que cero.");
        }

        if (!CurrencyCodes.IsValid(targetCurrency))
        {
            throw new ArgumentException($"Moneda destino '{targetCurrency}' no soportada.", nameof(targetCurrency));
        }

        if (string.Equals(Currency, targetCurrency, StringComparison.Ordinal))
        {
            return this;
        }

        return new MonetaryAmount(Amount * explicitExchangeRate, targetCurrency);
    }

    public static IReadOnlyDictionary<string, decimal> SumByCurrency(IEnumerable<MonetaryAmount> items)
    {
        var totals = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            { CurrencyCodes.CRC, 0m },
            { CurrencyCodes.USD, 0m }
        };

        foreach (var item in items)
        {
            totals[item.Currency] = decimal.Round(totals[item.Currency] + item.Amount, 2, MidpointRounding.AwayFromZero);
        }

        return totals;
    }
}
