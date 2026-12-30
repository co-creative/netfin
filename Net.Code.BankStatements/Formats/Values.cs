using System.Globalization;
using System.Text.RegularExpressions;

namespace Net.Code.BankStatements.Formats;

/// <summary>Reads the amounts, dates and account numbers of Belgian banks, whatever the culture of the computer is.</summary>
internal static partial class Values
{
    private static readonly string[] DateFormats = ["d/M/yyyy", "d-M-yyyy", "yyyy-M-d"];

    /// <summary>Reads <c>-1.234,56</c>, <c>1 234,56</c>, <c>1234.56</c> and <c>12</c>. <c>1.234</c> is a thousand, as Belgian banks write it.</summary>
    public static bool TryAmount(string text, out decimal amount)
    {
        amount = 0;
        var compact = Spaces().Replace(text, "");
        if (!AmountShape().IsMatch(compact))
        {
            return false;
        }

        var invariant = DecimalPoint().IsMatch(compact) ? compact : compact.Replace(".", "", StringComparison.Ordinal).Replace(',', '.');
        return decimal.TryParse(invariant, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
    }

    public static bool TryDate(string text, bool excel, out DateOnly date)
    {
        if (DateOnly.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return true;
        }

        // Excel stores a date as the number of days since 30 December 1899. The limits are the years 1954 and 2119.
        if (excel && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var days) && days is > 20000 and < 80000)
        {
            date = DateOnly.FromDateTime(DateTime.FromOADate(days));
            return true;
        }

        return false;
    }

    /// <summary>
    /// An IBAN without spaces; for a Belgian account number of 12 digits, its IBAN; for anything else, the text itself.
    /// </summary>
    public static string? Account(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var compact = Separators().Replace(text, "").ToUpperInvariant();
        if (IsIban(compact))
        {
            return compact;
        }

        if (compact.Length == 12 && compact.All(char.IsAsciiDigit))
        {
            var number = long.Parse(compact[..10], CultureInfo.InvariantCulture) % 97;
            if ((number == 0 ? 97 : number) == int.Parse(compact[10..], CultureInfo.InvariantCulture))
            {
                // B = 11 and E = 14, followed by 00 for the check digits.
                var check = 98 - (long.Parse(compact + "111400", CultureInfo.InvariantCulture) % 97);
                return string.Create(CultureInfo.InvariantCulture, $"BE{check:00}{compact}");
            }
        }

        return text.Trim();
    }

    public static bool IsIban(string text)
    {
        if (!IbanShape().IsMatch(text))
        {
            return false;
        }

        var remainder = 0;
        foreach (var c in text.AsSpan(4).ToString() + text[..4])
        {
            remainder = char.IsAsciiDigit(c) ? ((remainder * 10) + (c - '0')) % 97 : ((remainder * 100) + (c - 'A' + 10)) % 97;
        }

        return remainder == 1;
    }

    /// <summary>One space where the bank has several, and null for nothing.</summary>
    public static string? Clean(string? text) =>
        text is null || Spaces().Replace(text, " ").Trim() is not { Length: > 0 } clean ? null : clean;

    [GeneratedRegex(@"[\s\u00A0\u202F]+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"[\s\u00A0.\-/]+")]
    private static partial Regex Separators();

    [GeneratedRegex(@"^[+-]?(\d+|\d{1,3}(\.\d{3})+)(,\d{1,2})?$|^[+-]?\d+\.\d{1,2}$")]
    private static partial Regex AmountShape();

    [GeneratedRegex(@"^[+-]?\d+\.\d{1,2}$")]
    private static partial Regex DecimalPoint();

    [GeneratedRegex(@"^[A-Z]{2}\d{2}[A-Z0-9]{11,30}$")]
    private static partial Regex IbanShape();
}
