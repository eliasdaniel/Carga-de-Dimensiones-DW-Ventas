using System.Data;
using System.Text.RegularExpressions;

namespace AnalisisVentas.Data.Persistence.Cleaning;

/// <summary>
/// Utilidades de limpieza/normalización de datos (fase de Transformación del ETL).
/// Se aplican en los cargadores antes de escribir en las dimensiones, para que
/// el DW reciba datos válidos y con formato consistente.
/// </summary>
public static partial class DataCleaner
{
    /// <summary>Recorta espacios, colapsa espacios múltiples y devuelve DBNull si queda vacío.</summary>
    public static object CleanText(string? value, int maxLength = int.MaxValue)
    {
        if (string.IsNullOrWhiteSpace(value)) return DBNull.Value;
        var s = WhitespaceRegex().Replace(value.Trim(), " ");
        if (s.Length > maxLength) s = s[..maxLength];
        return s.Length == 0 ? DBNull.Value : s;
    }

    /// <summary>Elimina el texto entre paréntesis (y los paréntesis) y normaliza espacios.</summary>
    public static object RemoveParenthetical(string? value, int maxLength = int.MaxValue)
    {
        if (string.IsNullOrWhiteSpace(value)) return DBNull.Value;
        var s = ParentheticalRegex().Replace(value, " ");
        return CleanText(s, maxLength);
    }

    /// <summary>Valida un email básico; si no es válido devuelve DBNull.</summary>
    public static object CleanEmail(string? value, int maxLength = int.MaxValue)
    {
        if (string.IsNullOrWhiteSpace(value)) return DBNull.Value;
        var s = value.Trim().ToLowerInvariant();
        if (!EmailRegex().IsMatch(s)) return DBNull.Value;
        if (s.Length > maxLength) return DBNull.Value; // demasiado largo -> se descarta
        return s;
    }

    /// <summary>
    /// Limpia y da formato a un teléfono: elimina la extensión (x123), se queda
    /// con los dígitos y aplica el formato local <c>XXX-XXX-XXXX</c> usando los
    /// últimos 10 dígitos (se descarta el código de país para un formato
    /// uniforme). Si quedan menos de 7 dígitos se considera inválido (DBNull).
    /// </summary>
    public static object CleanPhone(string? value, int maxLength = 15)
    {
        if (string.IsNullOrWhiteSpace(value)) return DBNull.Value;

        var s = value.Trim();
        // Quitar extensión: todo desde 'x' / 'X'
        var extIdx = s.IndexOf('x', StringComparison.OrdinalIgnoreCase);
        if (extIdx >= 0) s = s[..extIdx];

        var digits = DigitsRegex().Replace(s, "");
        if (digits.Length < 7) return DBNull.Value; // inválido

        // Formato local con los últimos 10 dígitos: XXX-XXX-XXXX
        if (digits.Length >= 10)
        {
            var d = digits[^10..];
            return $"{d[..3]}-{d[3..6]}-{d[6..]}";
        }
        // 7-9 dígitos: XXX-XXXX (mejor esfuerzo)
        if (digits.Length >= 7)
            return $"{digits[..3]}-{digits[3..]}";

        return DBNull.Value;
    }

    [GeneratedRegex(@"\s+")] private static partial Regex WhitespaceRegex();
    [GeneratedRegex(@"\s*\([^)]*\)")] private static partial Regex ParentheticalRegex();
    [GeneratedRegex(@"[^\d]")] private static partial Regex DigitsRegex();
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")] private static partial Regex EmailRegex();
}
