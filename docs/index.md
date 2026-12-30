# Net.Code.BankStatements

Reads the files that Belgian banks let you download and gives you one kind of transaction, whatever the bank.

```csharp
using Net.Code.BankStatements;

// What ING exports; normally BankStatement.ReadFile("export.csv").
var file = """
    Rekeningnummer;Naam van de rekening;Rekening tegenpartij;Omzetnummer;Boekingsdatum;Valutadatum;Bedrag;Munteenheid;Omschrijving;Detail van de omzet;Bericht
    BE71096123456769;AN VOORBEELD;;12;02/01/2026;02/01/2026;-12,50;EUR;Overschrijving in euro (SEPA): ING app Naar: Bakkerij Voorbeeld - BE68539007547034 Mededeling: brood;;
    """;

var statement = BankStatement.Read(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(file)));
foreach (var t in statement.Transactions)
{
    Console.WriteLine($"{t.ValueDate:yyyy-MM-dd} {t.Amount} {t.CounterpartyName}: {t.Message}");
}
// 2026-01-02 -12.50 Bakkerij Voorbeeld: brood
```

- **It recognises the bank** from the content, not from the name of the file.
- **It finds the other party.** ING puts the name, the address and the message in one text; you get them apart.
- **It never drops an amount silently.** A line it can't read is an error with its row number, and a line that isn't a transaction is listed in `Skipped`.
- **It works in the browser**, and doesn't depend on the culture of the computer.

## The files it reads

| Bank | File |
|---|---|
| ING Belgium | CSV |
| BNP Paribas Fortis | CSV |
| Argenta | Excel (.xlsx) |

ING can have Dutch or English column names; the others only Dutch ones. The layouts that ING and BNP Paribas Fortis used
before about 2020 are not read: download those years again.

## When to choose something else

This library reads files that a person downloads. To receive statements automatically, use the CODA files or the payment
services (PSD2) of your bank. It doesn't categorise transactions and doesn't store them.

[Install the package](INSTALL.md), then follow the [quickstart](QUICKSTART.md).
