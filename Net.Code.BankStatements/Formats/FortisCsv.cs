using System.Text.RegularExpressions;

namespace Net.Code.BankStatements.Formats;

/// <summary>The CSV export of BNP Paribas Fortis. Only the address of the other party has to come from the details.</summary>
internal static partial class FortisCsv
{
    public static BankStatement? TryRead(Table table) =>
        !table.IsExcel && table.Has("Volgnummer", "Uitvoeringsdatum", "Valutadatum", "Bedrag", "Valuta rekening", "Rekeningnummer", "Type verrichting", "Details")
            ? table.ToStatement(BankStatementFormat.BnpParibasFortisCsv, Read)
            : null;

    private static (BankTransaction? Transaction, SkippedLine? Skipped) Read(Table.Cells cells)
    {
        var details = cells.TextOrNull("Details");
        var kind = cells.Text("Type verrichting");
        if (cells.Text("Status").Equals("Geweigerd", StringComparison.OrdinalIgnoreCase))
        {
            return (null, new SkippedLine(cells.Line, SkipReason.Refused, cells.TextOrNull("Reden van weigering") ?? details ?? kind));
        }

        // "2026-": the bank gives the number a day later. Without it, the next export would give the transaction a second time.
        var number = cells.Required("Volgnummer");
        if (number.EndsWith('-'))
        {
            return (null, new SkippedLine(cells.Line, SkipReason.Pending, details ?? kind));
        }

        var name = Values.Clean(cells.TextOrNull("Naam van de tegenpartij"));
        return (new BankTransaction
        {
            Account = Values.Account(cells.Required("Rekeningnummer"))!,
            Reference = number,
            BookingDate = cells.Date("Uitvoeringsdatum"),
            ValueDate = cells.Date("Valutadatum"),
            Amount = cells.Amount("Bedrag"),
            Currency = cells.Required("Valuta rekening"),
            CounterpartyAccount = Values.Account(cells.TextOrNull("Tegenpartij")),
            CounterpartyName = name,
            CounterpartyAddress = AddressIn(details, name),
            Message = Values.Clean(cells.TextOrNull("Mededeling")),
            Description = kind,
            Details = details,
        }, null);
    }

    // "... BIC GEBABEBB VOORBEELD BV KERKSTRAAT 12 3500 HASSELT MEDEDELING : ..."
    private static PostalAddress? AddressIn(string? details, string? name)
    {
        if (name is null || Values.Clean(details) is not { } text || text.IndexOf(name, StringComparison.OrdinalIgnoreCase) is not (>= 0 and var start))
        {
            return null;
        }

        var rest = text[(start + name.Length)..];
        return Addresses.Parse(End().Match(rest) is { Success: true } end ? rest[..end.Index] : rest);
    }

    [GeneratedRegex(@"\b(?:ZONDER MEDEDELING|MEDEDELING|REFERTE OPDRACHTGEVER|BANKREFERENTIE|UITGEVOERD OP|VALUTADATUM)\b", RegexOptions.IgnoreCase)]
    private static partial Regex End();
}
