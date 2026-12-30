<!-- Generated from docs/USING.md by: dotnet run --project Net.Code.BankStatements.Site -- docs --skill plugins/netbank/skills/netbank/SKILL.md. Do not edit. -->

# Reading statements

`BankStatement.ReadFile`, `Read` and `ReadAsync` recognise the bank by the names of the columns. Their order doesn't
matter, and neither does the encoding (UTF-8 or Windows-1252).

## The fields of a transaction

| Field | What |
|---|---|
| `Account` | Your account, as an IBAN without spaces. An old Belgian number of 12 digits becomes its IBAN. |
| `Reference` | The bank's own number for the transaction. |
| `BookingDate`, `ValueDate` | The day it was booked, and the day it counts for the balance. |
| `Amount`, `Currency` | Negative when money leaves the account. |
| `CounterpartyName`, `CounterpartyAccount`, `CounterpartyAddress` | The other party. Null when the file doesn't say. |
| `Message` | What the payer wrote. |
| `Description`, `Details` | The bank's own text. `Details` is unchanged, to look up anything else. |

## Read the same transaction only once

Exports overlap. `Account` and `Reference` together identify a transaction:

```csharp
using Net.Code.BankStatements;

static List<BankTransaction> Merge(IEnumerable<BankTransaction> known, BankStatement statement) =>
    [.. known.Concat(statement.Transactions).DistinctBy(t => (t.Account, t.Reference))];

Console.WriteLine(Merge([], BankStatement.Read(new MemoryStream("""
    Rekeningnummer;Naam van de rekening;Rekening tegenpartij;Omzetnummer;Boekingsdatum;Valutadatum;Bedrag;Munteenheid;Omschrijving;Detail van de omzet;Bericht
    BE71096123456769;AN VOORBEELD;;12;02/01/2026;02/01/2026;-12,50;EUR;Betaling;;
    BE71096123456769;AN VOORBEELD;;12;02/01/2026;02/01/2026;-12,50;EUR;Betaling;;
    """u8.ToArray()))).Count);
// 1
```

ING numbers the transactions from 1 every year, so the reference has the year of the booking date in it: `2026-0012`.

## Lines that are not transactions

`Skipped` lists them with a reason: `Notice` for a message from the bank without an amount, `Refused` for a payment
that BNP Paribas Fortis refused, and `Pending` for a payment that it hasn't numbered yet. A pending payment is a transaction
in a later export.

## Errors

`BankStatementException` says what is wrong. `Line` is the row, where the header is row 1, or null when the file itself
isn't a statement that can be read. Nothing is returned then, so half a file is never mistaken for a complete one.

## What to know about the banks

- **ING** has no columns for the name, the address and the message. They come from the text of the bank, so check them
  before you rely on them. A card payment gives the name of the shop.
- **Argenta** exports at most 250 transactions at a time. With exactly 250 in a file, download shorter periods.
