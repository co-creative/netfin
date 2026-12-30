using System.Globalization;

namespace Net.Code.BankStatements.Formats;

/// <summary>The CSV export of ING Belgium. The name, address and message of the other party are in the text of the bank.</summary>
internal static class IngCsv
{
    public static BankStatement? TryRead(Table table) =>
        !table.IsExcel && table.Has("Rekeningnummer", "Rekening tegenpartij", "Omzetnummer", "Boekingsdatum", "Valutadatum", "Bedrag", "Munteenheid", "Omschrijving", "Detail van de omzet")
            ? table.ToStatement(BankStatementFormat.IngCsv, Read)
            : null;

    private static (BankTransaction? Transaction, SkippedLine? Skipped) Read(Table.Cells cells)
    {
        var description = cells.Text("Omschrijving");
        var details = cells.TextOrNull("Detail van de omzet");
        var notice = Values.Clean(cells.TextOrNull("Bericht"));
        var amount = cells.Amount("Bedrag");
        if (amount == 0)
        {
            return (null, new SkippedLine(cells.Line, SkipReason.Notice, notice ?? Values.Clean(description) ?? ""));
        }

        var number = cells.Required("Omzetnummer");
        if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var sequence))
        {
            throw cells.Wrong("Omzetnummer", $"is not a number: '{number}'");
        }

        var booked = cells.Date("Boekingsdatum");
        var other = IngDetails.Parse(description, details ?? "");
        return (new BankTransaction
        {
            Account = Values.Account(cells.Required("Rekeningnummer"))!,

            // ING starts again from 1 every year.
            Reference = string.Create(CultureInfo.InvariantCulture, $"{booked.Year}-{sequence:0000}"),
            BookingDate = booked,
            ValueDate = cells.Date("Valutadatum"),
            Amount = amount,
            Currency = cells.Required("Munteenheid"),
            CounterpartyAccount = Values.Account(cells.TextOrNull("Rekening tegenpartij")) ?? other.Account,
            CounterpartyName = other.Name,
            CounterpartyAddress = other.Address,
            Message = other.Message ?? notice,
            Description = Values.Clean(description) ?? "",
            Details = details,
        }, null);
    }
}
