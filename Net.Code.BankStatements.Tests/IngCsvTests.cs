namespace Net.Code.BankStatements.Tests;

public sealed class IngCsvTests
{
    [Test]
    public async Task Reads_every_column()
    {
        var statement = Samples.Csv(Samples.IngHeader, Samples.IngLine("Overschrijving in euro (SEPA): ING app Naar: Bakkerij Voorbeeld BV - BE68539007547034 Mededeling: brood", "tekst", "-1.234,56", other: "539-0075470-34"));

        await Assert.That(statement.Format).IsEqualTo(BankStatementFormat.IngCsv);
        await Assert.That(statement.Skipped).IsEmpty();
        await Assert.That(statement.Transactions.Single()).IsEqualTo(new BankTransaction
        {
            Account = Samples.Account,
            Reference = "2026-0012",
            BookingDate = new DateOnly(2026, 1, 2),
            ValueDate = new DateOnly(2025, 12, 31),
            Amount = -1234.56m,
            Currency = "EUR",
            CounterpartyAccount = Samples.Other,
            CounterpartyName = "Bakkerij Voorbeeld BV",
            Message = "brood",
            Description = "Overschrijving in euro (SEPA): ING app Naar: Bakkerij Voorbeeld BV - BE68539007547034 Mededeling: brood",
            Details = "tekst",
        });
    }

    [Test]
    [Arguments("Instantoverschrijving in euro Van: AN VOORBEELD - BE68539007547034 Instant op 21/01 - 19:51:11 Mededeling: etentje", "etentje")]
    [Arguments("Overschrijving in euro (SEPA): Payconiq Naar: AN VOORBEELD - BE68539007547034 Persoonlijke info: 4b936a", null)]
    [Arguments("Virement en euros (SEPA): Home'Bank   Vers: AN VOORBEELD - BE68539007547034", null)]
    [Arguments("Overschrijving in euro (SEPA) Van: AN VOORBEELD - BE68539007547034 Mededeling: Type 2 Rekening maart Persoonlijke info: x", "Type 2 Rekening maart")]
    public async Task Finds_the_other_party_in_the_description(string description, string? message)
    {
        var t = Samples.Ing(description);
        await Assert.That((t.CounterpartyName, t.CounterpartyAccount, t.Message)).IsEqualTo(("AN VOORBEELD", Samples.Other, message));
    }

    [Test]
    [Arguments("Overschrijving in euro (SEPA)          Van: AN VOORBEELD VZW          KERKSTRAAT 12          3500        HASSELT          België          IBAN: BE68539007547034          Mededeling:          gift")]
    [Arguments("Betalingsopdracht:   Opdrachtgever:   IBAN: BE68539007547034   AN VOORBEELD VZW   KERKSTRAAT 12   3500    HASSELT   Mededeling:   gift")]
    [Arguments("Overschrijving in euro (SEPA) Van: AN VOORBEELD VZW KERKSTRAAT 12 3500 HASSELT IBAN: BE68539007547034 Mededeling: gift")]
    public async Task Finds_the_name_and_the_address_in_the_details(string details)
    {
        var t = Samples.Ing("Overschrijving in euro", details);
        await Assert.That(t.CounterpartyName).IsEqualTo("AN VOORBEELD VZW");
        await Assert.That(t.CounterpartyAddress).IsEqualTo(new PostalAddress("KERKSTRAAT 12", "3500", "HASSELT"));
        await Assert.That((t.CounterpartyAccount, t.Message)).IsEqualTo((Samples.Other, "gift"));
    }

    [Test]
    public async Task The_name_from_the_description_goes_with_the_address_from_the_details()
    {
        var t = Samples.Ing("Overschrijving in euro (SEPA) Van: AN VOORBEELD - BE68539007547034", "Overschrijving in euro (SEPA)   Van: AN VOORBEELD    KERKSTRAAT 12    3500   HASSELT    IBAN: BE68539007547034");
        await Assert.That((t.CounterpartyName, t.CounterpartyAddress?.City)).IsEqualTo(("AN VOORBEELD", "HASSELT"));
    }

    [Test]
    [Arguments("DEBET VOOR EEN DOMICILIERING IN EURO (SEPA)  Vandaag, debiteren wij uw rekening voor:  Verzekering Voorbeeld NV   Rekening: BE68539007547034  Mededeling: POL.1")]
    [Arguments("DEBET VOOR EEN DOMICILIERING IN EURO (SEPA)  Vandaag, debiteren wij uw rekening voor: Verzekering Voorbeeld NV Identificatienr:  BE74 ZZZ 0123456789 Rekening: BE68539007547034 BIC: KREDBEBB Mandaat: 1 Mededeling: POL.1")]
    public async Task Reads_a_direct_debit(string details)
    {
        var t = Samples.Ing("Domiciliëring in euro (SEPA) Bericht als bijlage", details);
        await Assert.That((t.CounterpartyName, t.CounterpartyAccount, t.Message)).IsEqualTo(("Verzekering Voorbeeld NV", Samples.Other, "POL.1"));
    }

    [Test]
    [Arguments("Betaling Bancontact 02/03/25 - 12.29 uur - BROODJES & CO - BRUSSEL - BEL Kaartnummer 6703 93XX", "BROODJES & CO")]
    [Arguments("Aankoop Maestro 14/02 - 8.36 uur - KOFFIEBAR            HASSELT - BEL Kaartnummer 6703", "KOFFIEBAR HASSELT")]
    [Arguments("P2P Mobile - Transfer Bancontact 24/07/23 - 12.11 uur - VOORBEELD AN Kaartnummer 6703", "VOORBEELD AN")]
    [Arguments("Betaling ACC 539-0075470-34 1234567 123 VOORBEELD-DE TEST        0", "VOORBEELD-DE TEST")]
    [Arguments("Betaling (Bancontact)", null)]
    [Arguments("Kostenafrekening nr. 1", null)]
    public async Task Reads_the_shop_of_a_card_payment(string description, string? name) =>
        await Assert.That(Samples.Ing(description).CounterpartyName).IsEqualTo(name);

    [Test]
    public async Task Reads_the_labels_of_Record_Bank()
    {
        var t = Samples.Ing("Record Bank transaction", "Rekening begunstigde : BE68 5390 0754 7034      BIC-code : ARSPBE22XXX    Naam begunstigde : An Voorbeeld      Adres begunstigde :      Mededeling : huur");
        await Assert.That((t.CounterpartyName, t.CounterpartyAccount, t.Message)).IsEqualTo(("An Voorbeeld", Samples.Other, "huur"));
    }

    [Test]
    public async Task A_notice_is_skipped_but_an_amount_never_is()
    {
        var statement = Samples.Csv(Samples.IngHeader, Samples.IngLine("Info", amount: "0,00", notice: "Nieuwe tarieven"), Samples.IngLine("Iets", notice: "Let op"));
        await Assert.That(statement.Skipped.Single()).IsEqualTo(new SkippedLine(2, SkipReason.Notice, "Nieuwe tarieven"));
        await Assert.That(statement.Transactions.Single().Message).IsEqualTo("Let op");
    }

    [Test]
    public async Task Reads_English_column_names()
    {
        var statement = Samples.Csv(Samples.IngEnglishHeader, Samples.IngLine("Overschrijving in euro (SEPA) Van: AN VOORBEELD - BE68539007547034"));
        await Assert.That((statement.Format, statement.Transactions.Single().CounterpartyName)).IsEqualTo((BankStatementFormat.IngCsv, "AN VOORBEELD"));
    }

    [Test]
    public async Task A_notice_can_be_without_an_amount_but_a_transaction_cannot()
    {
        var notice = $"{Samples.Account};JAN VOORBEELD;;3;02/01/2026;;;;;;Nieuwe tarieven";
        await Assert.That(Samples.Csv(Samples.IngHeader, notice).Skipped.Single()).IsEqualTo(new SkippedLine(2, SkipReason.Notice, "Nieuwe tarieven"));
        await Assert.That(() => Samples.Csv(Samples.IngHeader, Samples.IngLine("a", amount: ""))).Throws<BankStatementException>();
    }

    [Test]
    public async Task A_wrong_line_is_an_error_with_its_number()
    {
        var e = await Assert.That(() => Samples.Csv(Samples.IngHeader, Samples.IngLine("a"), Samples.IngLine("b", amount: "12,5O"))).Throws<BankStatementException>();
        await Assert.That(e!.Line).IsEqualTo(3);
        await Assert.That(e.Message).IsEqualTo("Row 3: 'Bedrag' is not an amount: '12,5O'.");
    }
}
