using System.Globalization;
using Net.Code.BankStatements.Formats;

namespace Net.Code.BankStatements.Tests;

public sealed class ValuesTests
{
    [Test]
    [Arguments("12", "12")]
    [Arguments("-12,5", "-12.5")]
    [Arguments("+ 1.500", "1500")]
    [Arguments("1.234.567,89", "1234567.89")]
    [Arguments("1 234,56", "1234.56")]
    [Arguments("1234.56", "1234.56")]
    public async Task Reads_an_amount(string text, string expected)
    {
        await Assert.That(Values.TryAmount(text, out var amount)).IsTrue();
        await Assert.That(amount).IsEqualTo(decimal.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Test]
    [Arguments("1,234.56")]
    [Arguments("12.34.56")]
    [Arguments("1,2345")]
    [Arguments("EUR 5")]
    public async Task Refuses_an_unclear_amount(string text) => await Assert.That(Values.TryAmount(text, out _)).IsFalse();

    [Test]
    [Arguments("be71 0961 2345 6769", "BE71096123456769")]
    [Arguments("539-0075470-34", "BE68539007547034")]
    [Arguments("539-0075470-35", "539-0075470-35")]
    [Arguments("BE72096123456769", "BE72096123456769")]
    [Arguments(" 1234 ", "1234")]
    [Arguments(" ", null)]
    public async Task Reads_an_account(string text, string? expected) => await Assert.That(Values.Account(text)).IsEqualTo(expected);

    [Test]
    [Arguments("AN VOORBEELD LANGE DORPSSTRAAT 1 9000 GENT België", "AN VOORBEELD LANGE", "DORPSSTRAAT 1")]
    [Arguments("AN VOORBEELD RUE HAUTE 5 1000 BRUXELLES", "AN VOORBEELD", "RUE HAUTE 5")]
    [Arguments("AN VOORBEELD België", "AN VOORBEELD", null)]
    public async Task Splits_a_name_and_an_address(string text, string name, string? street)
    {
        var (actual, address) = Addresses.Split(text);
        await Assert.That((actual, address?.Street)).IsEqualTo((name, street));
    }
}
