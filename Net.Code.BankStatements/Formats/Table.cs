using System.Globalization;

namespace Net.Code.BankStatements.Formats;

/// <summary>The rows of a CSV or Excel file, with the columns found by name: their order doesn't matter.</summary>
internal sealed class Table
{
    private readonly Dictionary<string, int> _index = new(StringComparer.OrdinalIgnoreCase);

    public Table(bool isExcel, string[] columns, IReadOnlyList<Row> rows)
    {
        IsExcel = isExcel;
        Columns = columns;
        Rows = rows;
        for (var i = 0; i < columns.Length; i++)
        {
            _index.TryAdd(columns[i], i);
        }
    }

    public bool IsExcel { get; }

    public string[] Columns { get; }

    public IReadOnlyList<Row> Rows { get; }

    public bool Has(params ReadOnlySpan<string> columns)
    {
        foreach (var column in columns)
        {
            if (!_index.ContainsKey(column))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads every row with <paramref name="read"/>, which returns a transaction or a skipped line.</summary>
    public BankStatement ToStatement(BankStatementFormat format, Func<Cells, (BankTransaction? Transaction, SkippedLine? Skipped)> read)
    {
        var transactions = new List<BankTransaction>(Rows.Count);
        var skipped = new List<SkippedLine>();
        foreach (var row in Rows)
        {
            var (transaction, line) = read(new Cells(this, row));
            if (transaction is not null)
            {
                transactions.Add(transaction);
            }

            if (line is not null)
            {
                skipped.Add(line);
            }
        }

        return new BankStatement(format, transactions, skipped);
    }

    internal sealed record Row(int Line, string[] Values);

    internal readonly struct Cells(Table table, Row row)
    {
        public int Line => row.Line;

        /// <summary>The text of a cell, without the space around it; empty when the row or the file doesn't have it.</summary>
        public string Text(string column) =>
            table._index.TryGetValue(column, out var i) && i < row.Values.Length ? row.Values[i].Trim() : "";

        public string? TextOrNull(string column) => Text(column) is { Length: > 0 } text ? text : null;

        public string Required(string column) => TextOrNull(column) ?? throw Wrong(column, "is empty");

        public decimal Amount(string column)
        {
            var text = Required(column);
            return table.IsExcel && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                ? decimal.Round(number, 2)
                : Values.TryAmount(text, out var amount) ? amount : throw Wrong(column, $"is not an amount: '{text}'");
        }

        public DateOnly Date(string column)
        {
            var text = Required(column);
            return Values.TryDate(text, table.IsExcel, out var date) ? date : throw Wrong(column, $"is not a date: '{text}'");
        }

        public BankStatementException Wrong(string column, string problem) => new($"Row {row.Line}: '{column}' {problem}.") { Line = row.Line };
    }
}
