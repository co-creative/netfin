# Quickstart

Download a statement from your bank as CSV or Excel, and read it:

```csharp fragment
using Net.Code.BankStatements;

var statement = BankStatement.ReadFile("export.csv");

Console.WriteLine($"{statement.Format}: {statement.Transactions.Count} transactions");
foreach (var t in statement.Transactions)
{
    Console.WriteLine($"{t.ValueDate:d} {t.Amount,10} {t.CounterpartyName}");
}
```

In a Blazor app, read the uploaded file with `ReadAsync`:

```csharp fragment
await using var stream = e.File.OpenReadStream(maxAllowedSize: 10_000_000);
var statement = await BankStatement.ReadAsync(stream);
```

[Reading statements](USING.md) explains what each field holds.
