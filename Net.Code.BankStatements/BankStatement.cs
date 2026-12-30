using Net.Code.BankStatements.Formats;

namespace Net.Code.BankStatements;

/// <summary>What a bank statement file contains. The bank and the format are recognised from the content of the file.</summary>
/// <example><code>
/// var statement = BankStatement.ReadFile("export.csv");
/// foreach (var t in statement.Transactions) Console.WriteLine($"{t.ValueDate} {t.Amount} {t.CounterpartyName}");
/// </code></example>
public sealed class BankStatement
{
    internal BankStatement(BankStatementFormat format, IReadOnlyList<BankTransaction> transactions, IReadOnlyList<SkippedLine> skipped)
    {
        Format = format;
        Transactions = transactions;
        Skipped = skipped;
    }

    /// <summary>The kind of file.</summary>
    public BankStatementFormat Format { get; }

    /// <summary>The transactions, in the order of the file.</summary>
    public IReadOnlyList<BankTransaction> Transactions { get; }

    /// <summary>The lines that are not transactions, such as a refused payment. Nothing is left out without being listed here.</summary>
    public IReadOnlyList<SkippedLine> Skipped { get; }

    /// <summary>Reads a file.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The content of the statement.</returns>
    /// <exception cref="BankStatementException">The file is not a known statement, or a line in it is wrong.</exception>
    public static BankStatement ReadFile(string path) => Read(File.ReadAllBytes(path));

    /// <summary>Reads a stream to its end.</summary>
    /// <param name="stream">The content of the file. It stays open.</param>
    /// <returns>The content of the statement.</returns>
    /// <exception cref="BankStatementException">The file is not a known statement, or a line in it is wrong.</exception>
    public static BankStatement Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var content = new MemoryStream();
        stream.CopyTo(content);
        return Read(content.ToArray());
    }

    /// <summary>Reads a stream to its end, for a stream that can only be read asynchronously, such as an upload in Blazor.</summary>
    /// <param name="stream">The content of the file. It stays open.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The content of the statement.</returns>
    /// <exception cref="BankStatementException">The file is not a known statement, or a line in it is wrong.</exception>
    public static async Task<BankStatement> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var content = new MemoryStream();
        await stream.CopyToAsync(content, cancellationToken).ConfigureAwait(false);
        return Read(content.ToArray());
    }

    private static BankStatement Read(byte[] content)
    {
        var table = content.AsSpan().StartsWith("PK"u8) ? ExcelTable.Read(content) : CsvTable.Read(content);
        return IngCsv.TryRead(table) ?? FortisCsv.TryRead(table) ?? ArgentaExcel.TryRead(table)
            ?? throw new BankStatementException("This is not a statement of a bank that can be read. The columns are: " + string.Join(", ", table.Columns.Take(20)) + ".");
    }
}
