using System.Globalization;

namespace Net.Code.BankStatements.Formats;

/// <summary>The CSV export of ING Belgium. The name, address and message of the other party are in the text of the bank.</summary>
internal static class IngCsv
{
    private static readonly Names Dutch = new("Rekeningnummer", "Rekening tegenpartij", "Omzetnummer", "Boekingsdatum", "Valutadatum", "Bedrag", "Munteenheid", "Omschrijving", "Detail van de omzet", "Bericht");
    private static readonly Names English = new("Account Number", "Counterparty account", "Entry number", "Booking date", "Value date", "Amount", "Currency", "Description", "Entry Details", "Message");

    public static BankStatement? TryRead(Table table) => TryRead(table, Dutch) ?? TryRead(table, English);

    private static BankStatement? TryRead(Table table, Names names) =>
        !table.IsExcel && table.Has(names.Account, names.Counterparty, names.Number, names.Booked, names.Value, names.Amount, names.Currency, names.Description, names.Details)
            ? table.ToStatement(BankStatementFormat.IngCsv, cells => Read(cells, names))
            : null;

    private static (BankTransaction? Transaction, SkippedLine? Skipped) Read(Table.Cells cells, Names names)
    {
        var description = cells.Text(names.Description);
        var details = cells.TextOrNull(names.Details);
        var notice = Values.Clean(cells.TextOrNull(names.Notice));

        // A notice has the amount 0, or in some exports no amount at all.
        var amount = notice is not null && cells.TextOrNull(names.Amount) is null ? 0 : cells.Amount(names.Amount);
        if (amount == 0)
        {
            return (null, new SkippedLine(cells.Line, SkipReason.Notice, notice ?? Values.Clean(description) ?? ""));
        }

        var number = cells.Required(names.Number);
        if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var sequence))
        {
            throw cells.Wrong(names.Number, $"is not a number: '{number}'");
        }

        var booked = cells.Date(names.Booked);
        var other = IngDetails.Parse(description, details ?? "");
        return (new BankTransaction
        {
            Account = Values.Account(cells.Required(names.Account))!,

            // ING starts again from 1 every year.
            Reference = string.Create(CultureInfo.InvariantCulture, $"{booked.Year}-{sequence:0000}"),
            BookingDate = booked,
            ValueDate = cells.Date(names.Value),
            Amount = amount,
            Currency = cells.Required(names.Currency),
            CounterpartyAccount = Values.Account(cells.TextOrNull(names.Counterparty)) ?? other.Account,
            CounterpartyName = other.Name,
            CounterpartyAddress = other.Address,
            Message = other.Message ?? notice,
            Description = Values.Clean(description) ?? "",
            Details = details,
        }, null);
    }

    /// <summary>The names of the columns, which are in the language of the person who exports. The texts of the bank are not.</summary>
    private sealed record Names(string Account, string Counterparty, string Number, string Booked, string Value, string Amount, string Currency, string Description, string Details, string Notice);
}
