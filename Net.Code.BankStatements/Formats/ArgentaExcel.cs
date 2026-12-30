namespace Net.Code.BankStatements.Formats;

/// <summary>The Excel export of Argenta. Everything has a column of its own.</summary>
internal static class ArgentaExcel
{
    public static BankStatement? TryRead(Table table) =>
        table.IsExcel && table.Has("Rekening", "Boekdatum", "Valutadatum", "Referentie", "Beschrijving", "Bedrag", "Munt", "Naam tegenpartij")
            ? table.ToStatement(BankStatementFormat.ArgentaExcel, cells => (Read(cells), null))
            : null;

    private static BankTransaction Read(Table.Cells cells) => new()
    {
        Account = Values.Account(cells.Required("Rekening"))!,
        Reference = cells.Required("Referentie"),
        BookingDate = cells.Date("Boekdatum"),
        ValueDate = cells.Date("Valutadatum"),
        Amount = cells.Amount("Bedrag"),
        Currency = cells.Required("Munt"),
        CounterpartyAccount = Values.Account(cells.TextOrNull("Rekening tegenpartij")),
        CounterpartyName = Values.Clean(cells.TextOrNull("Naam tegenpartij")),
        Message = Values.Clean(cells.TextOrNull("Mededeling")),
        Description = cells.Text("Beschrijving"),
    };
}
