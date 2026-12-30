using System.Globalization;
using System.Text;

namespace Net.Code.BankStatements.Tests;

public sealed class OtherFormatTests
{
    private static string Fortis(string status = "Geaccepteerd", string reason = "", string details = "OVERSCHRIJVING IN EURO VAN REKENING BE68 5390 0754 7034 BIC GKCCBEBB VOORBEELD AN KERKSTRAAT 12 3500 HASSELT MEDEDELING : GIFT BANKREFERENTIE : 1") =>
        $"2026-00007;3/01/2026;05/01/2026;50;EUR;BE71 0961 2345 6769;Overschrijving in euro;BE68539007547034;VOORBEELD AN;GIFT;{details};{status};{reason}";

    [Test]
    public async Task Reads_Fortis()
    {
        var statement = Samples.Csv(Samples.FortisHeader, Fortis());
        var t = statement.Transactions.Single();
        await Assert.That(statement.Format).IsEqualTo(BankStatementFormat.BnpParibasFortisCsv);
        await Assert.That((t.Account, t.Reference, t.Amount, t.Currency)).IsEqualTo((Samples.Account, "2026-00007", 50m, "EUR"));
        await Assert.That((t.BookingDate, t.ValueDate)).IsEqualTo((new DateOnly(2026, 1, 3), new DateOnly(2026, 1, 5)));
        await Assert.That((t.CounterpartyName, t.CounterpartyAccount, t.Message, t.Description)).IsEqualTo(("VOORBEELD AN", Samples.Other, "GIFT", "Overschrijving in euro"));
        await Assert.That(t.CounterpartyAddress).IsEqualTo(new PostalAddress("KERKSTRAAT 12", "3500", "HASSELT"));
    }

    [Test]
    public async Task A_refused_payment_is_skipped()
    {
        var statement = Samples.Csv(Samples.FortisHeader, Fortis("Geweigerd", "Saldo ontoereikend"));
        await Assert.That(statement.Transactions).IsEmpty();
        await Assert.That(statement.Skipped.Single()).IsEqualTo(new SkippedLine(2, SkipReason.Refused, "Saldo ontoereikend"));
    }

    [Test]
    public async Task A_payment_without_a_number_is_pending()
    {
        var statement = Samples.Csv(Samples.FortisHeader, Fortis(details: "OVERSCHRIJVING").Replace("2026-00007", "2026-", StringComparison.Ordinal));
        await Assert.That(statement.Transactions).IsEmpty();
        await Assert.That(statement.Skipped.Single()).IsEqualTo(new SkippedLine(2, SkipReason.Pending, "OVERSCHRIJVING"));
    }

    [Test]
    public async Task Details_without_an_address_give_no_address() =>
        await Assert.That(Samples.Csv(Samples.FortisHeader, Fortis(details: "BETALING MET DEBETKAART VOORBEELD AN 05/01/2026")).Transactions.Single().CounterpartyAddress).IsNull();

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Reads_Argenta(bool sharedStrings)
    {
        var statement = Samples.Read(Samples.Excel(sharedStrings, Samples.ArgentaHeader,
            [Samples.Account, 46024, 46025, "AR-1", "Betaling", -12.34, "EUR", 46024, "BE68 5390 0754 7034", "Bakkerij & Zonen", "brood"],
            [Samples.Account, "06-01-2026", 46028, "AR-2", "Rente", 0.1, "EUR", 46028, null, null, null]));
        var (first, second) = (statement.Transactions[0], statement.Transactions[1]);
        await Assert.That(statement.Format).IsEqualTo(BankStatementFormat.ArgentaExcel);
        await Assert.That((first.Account, first.Reference, first.Amount, first.Description)).IsEqualTo((Samples.Account, "AR-1", -12.34m, "Betaling"));
        await Assert.That((first.BookingDate, first.ValueDate)).IsEqualTo((new DateOnly(2026, 1, 2), new DateOnly(2026, 1, 3)));
        await Assert.That((first.CounterpartyAccount, first.CounterpartyName, first.Message)).IsEqualTo((Samples.Other, "Bakkerij & Zonen", "brood"));
        await Assert.That((second.BookingDate, second.Amount, second.CounterpartyName, second.Message)).IsEqualTo((new DateOnly(2026, 1, 6), 0.1m, null, null));
    }

    [Test]
    public async Task Reads_Windows_1252_and_UTF_8()
    {
        var text = Samples.IngHeader + "\n" + Samples.IngLine("Domiciliëring");
        await Assert.That(Samples.Read(CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetBytes(text)).Transactions[0].Description).IsEqualTo("Domiciliëring");
        await Assert.That(Samples.Read([.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text)]).Transactions[0].Description).IsEqualTo("Domiciliëring");
    }

    [Test]
    public async Task The_order_of_the_columns_does_not_matter()
    {
        var columns = Samples.FortisHeader.Split(';').Reverse();
        var values = Fortis().Split(';').Reverse();
        await Assert.That(Samples.Csv(string.Join(';', columns), string.Join(';', values)).Transactions[0].Amount).IsEqualTo(50m);
    }

    [Test]
    [Arguments("en-US")]
    [Arguments("nl-BE")]
    [Arguments("")]
    public async Task The_culture_of_the_computer_does_not_matter(string culture)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        await Assert.That(Samples.Csv(Samples.IngHeader, Samples.IngLine("a", amount: "-1234,56")).Transactions[0].Amount).IsEqualTo(-1234.56m);
        await Assert.That(Samples.Read(Samples.Excel(false, Samples.ArgentaHeader, [Samples.Account, 46024, 46024, "1", "x", -12.34, "EUR", 46024])).Transactions[0].Amount).IsEqualTo(-12.34m);
    }

    [Test]
    [Arguments("")]
    [Arguments("hello")]
    [Arguments("a;b\n1;2")]
    [Arguments("PK not a zip")]
    public async Task Another_file_is_refused(string text) =>
        await Assert.That(() => Samples.Read(Encoding.UTF8.GetBytes(text))).Throws<BankStatementException>();

    [Test]
    public async Task Reads_a_stream_asynchronously()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Samples.FortisHeader + "\n" + Fortis()));
        await Assert.That((await BankStatement.ReadAsync(stream)).Transactions.Count).IsEqualTo(1);
    }
}
