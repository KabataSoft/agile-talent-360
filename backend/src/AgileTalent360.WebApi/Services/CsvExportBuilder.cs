using System.Globalization;
using System.Text;

namespace AgileTalent360.WebApi.Services;

/// <summary>
/// Constructor determinístico de archivos CSV (RFC 4180) en UTF-8 con BOM compatible con Microsoft Excel
/// y protección activa contra inyección de fórmulas en celdas textuales (OWASP CSV Injection Prevention).
/// </summary>
public sealed class CsvExportBuilder
{
    private static readonly char[] DangerousFormulaPrefixes = { '=', '+', '-', '@', '\t', '\r' };
    private readonly IReadOnlyList<string> _headers;
    private readonly List<IReadOnlyList<string>> _rows = new();

    public CsvExportBuilder(IReadOnlyList<string> headers)
    {
        if (headers is null || headers.Count == 0)
        {
            throw new ArgumentException("El archivo CSV requiere al menos una columna de encabezado.", nameof(headers));
        }

        _headers = headers;
    }

    public int RowCount => _rows.Count;

    public void AddRow(params CsvCellValue[] values)
    {
        if (values.Length != _headers.Count)
        {
            throw new InvalidOperationException(
                $"La fila CSV contiene {values.Length} columnas, pero el encabezado define {_headers.Count}.");
        }

        var formatted = new string[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            formatted[i] = FormatAndEscapeCell(values[i]);
        }

        _rows.Add(formatted);
    }

    public byte[] BuildUtf8WithBomBytes()
    {
        var sb = new StringBuilder(capacity: (_rows.Count + 2) * _headers.Count * 20);

        for (var i = 0; i < _headers.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(EscapeRfc4180(SanitizeFormulaText(_headers[i])));
        }
        sb.Append("\r\n");

        foreach (var row in _rows)
        {
            for (var i = 0; i < row.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(row[i]);
            }
            sb.Append("\r\n");
        }

        var bodyBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var preamble = Encoding.UTF8.GetPreamble(); // 0xEF, 0xBB, 0xBF
        var output = new byte[preamble.Length + bodyBytes.Length];
        Buffer.BlockCopy(preamble, 0, output, 0, preamble.Length);
        Buffer.BlockCopy(bodyBytes, 0, output, preamble.Length, bodyBytes.Length);
        return output;
    }

    public static string SanitizeFormulaText(string? rawText)
    {
        if (string.IsNullOrEmpty(rawText))
        {
            return string.Empty;
        }

        if (DangerousFormulaPrefixes.Contains(rawText[0]))
        {
            return "'" + rawText;
        }

        var trimmedStart = rawText.TrimStart(' ', '\n');
        if (trimmedStart.Length > 0 && DangerousFormulaPrefixes.Contains(trimmedStart[0]))
        {
            return "'" + rawText;
        }

        return rawText;
    }

    private static string FormatAndEscapeCell(CsvCellValue cell)
    {
        if (cell.RawFormatted is null)
        {
            return string.Empty;
        }

        var safeValue = cell.IsNumericOrSafeLiteral
            ? cell.RawFormatted
            : SanitizeFormulaText(cell.RawFormatted);

        return EscapeRfc4180(safeValue);
    }

    private static string EscapeRfc4180(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var requiresQuotes =
            value.IndexOfAny(new[] { ',', ';', '"', '\r', '\n' }) >= 0 ||
            char.IsWhiteSpace(value[0]) ||
            char.IsWhiteSpace(value[^1]);

        if (!requiresQuotes)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}

public readonly struct CsvCellValue
{
    public string? RawFormatted { get; }
    public bool IsNumericOrSafeLiteral { get; }

    private CsvCellValue(string? rawFormatted, bool isNumericOrSafeLiteral)
    {
        RawFormatted = rawFormatted;
        IsNumericOrSafeLiteral = isNumericOrSafeLiteral;
    }

    public static CsvCellValue Text(string? value) =>
        new(value, isNumericOrSafeLiteral: false);

    public static CsvCellValue BoolSpanish(bool value) =>
        new(value ? "Sí" : "No", isNumericOrSafeLiteral: true);

    public static CsvCellValue SyntheticLabel(bool isSynthetic) =>
        new(isSynthetic ? "Sí (Demostración sintética)" : "No (Operativo)", isNumericOrSafeLiteral: true);

    public static CsvCellValue Int(int? value) =>
        new(value?.ToString(CultureInfo.InvariantCulture), isNumericOrSafeLiteral: true);

    public static CsvCellValue Money(decimal? value) =>
        new(value?.ToString("0.00", CultureInfo.InvariantCulture), isNumericOrSafeLiteral: true);

    public static CsvCellValue Percent(decimal? value) =>
        new(value?.ToString("0.0", CultureInfo.InvariantCulture), isNumericOrSafeLiteral: true);

    public static CsvCellValue IsoDateOrDateTime(string? isoValue) =>
        new(isoValue, isNumericOrSafeLiteral: true);
}
