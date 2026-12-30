using System.Text;
using Net.Code.Csv;

namespace Net.Code.BankStatements.Formats;

/// <summary>Reads a CSV file into a <see cref="Table"/>.</summary>
internal static class CsvTable
{
    public static Table Read(byte[] content)
    {
        var text = Decode(content);
        var end = text.AsSpan().IndexOfAny('\r', '\n');
        var header = end < 0 ? text : text[..end];
        if (!header.Contains(';', StringComparison.Ordinal) || header.Contains('\0', StringComparison.Ordinal))
        {
            throw new BankStatementException("This is not a statement of a bank that can be read: it is not an Excel file (.xlsx) or a CSV file with semicolons.");
        }

        var rows = new List<Table.Row>();
        string[]? columns = null;
        try
        {
            using var reader = ReadCsv.FromString(text, delimiter: ';', hasHeaders: false, missingFieldAction: MissingFieldAction.ReplaceByEmpty);
            var line = 0;
            while (reader.Read())
            {
                line++;
                var values = new string[reader.FieldCount];
                for (var i = 0; i < values.Length; i++)
                {
                    values[i] = reader.IsDBNull(i) ? "" : reader.GetString(i);
                }

                if (columns is null)
                {
                    columns = [.. values.Select(v => v.Trim())];
                }
                else if (values.Any(v => !string.IsNullOrWhiteSpace(v)))
                {
                    rows.Add(new Table.Row(line, values));
                }
            }
        }
        catch (Exception e) when (e is MalformedCsvException or MissingFieldCsvException)
        {
            throw new BankStatementException("The CSV file is damaged: " + e.Message, e);
        }

        return new Table(isExcel: false, columns ?? [], rows);
    }

    /// <summary>UTF-8 when the bytes are valid UTF-8, otherwise Windows-1252, which older exports use.</summary>
    private static string Decode(byte[] content)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(content).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(content);
        }
    }
}
