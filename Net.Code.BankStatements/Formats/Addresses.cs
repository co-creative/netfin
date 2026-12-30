using System.Text.RegularExpressions;

namespace Net.Code.BankStatements.Formats;

/// <summary>Finds a Belgian address in a text of the bank.</summary>
internal static partial class Addresses
{
    /// <summary>Reads <c>KERKSTRAAT 12 3500 HASSELT België</c>, or null when it is not an address.</summary>
    public static PostalAddress? Parse(string? text) =>
        Values.Clean(text) is { } clean && Address().Match(clean) is { Success: true } m
            ? new PostalAddress(m.Groups["street"].Value, m.Groups["code"].Value, m.Groups["city"].Value)
            : null;

    /// <summary>Splits <c>JAN PEETERS KERKSTRAAT 12 3500 HASSELT</c>, where nothing separates the name and the street.</summary>
    public static (string? Name, PostalAddress? Address) Split(string text) =>
        Values.Clean(text) is not { } clean ? (null, null)
        : StreetWord().Match(clean) is { Success: true } street && Parse(clean[street.Index..]) is { } address ? (clean[..street.Index].Trim(), address)
        : (Country().Replace(clean, ""), null);

    // The city is not a number, and the last code that fits is the postal code: a street can have a number of 4 digits.
    [GeneratedRegex(@"^(?<street>.*\S) (?:B-)?(?<code>[1-9]\d{3}) (?<city>[^\d,;:]+?)(?: (?:Belgi(?:ë|e|um|que)|BE))*$", RegexOptions.IgnoreCase)]
    private static partial Regex Address();

    [GeneratedRegex(@"(?<=\S )(?:\S*(?:straat|laan|weg|plein|dreef|baan|lei|markt|kaai|steeg)\b|(?:rue|avenue|chaussée|place|boulevard|route) )", RegexOptions.IgnoreCase)]
    private static partial Regex StreetWord();

    [GeneratedRegex(@"(?: (?:Belgi(?:ë|e|um|que)))+$", RegexOptions.IgnoreCase)]
    private static partial Regex Country();
}
