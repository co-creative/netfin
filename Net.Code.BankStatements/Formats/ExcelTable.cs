using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace Net.Code.BankStatements.Formats;

/// <summary>Reads the first sheet of an .xlsx file into a <see cref="Table"/>: only the values, which is all that a statement has.</summary>
internal static class ExcelTable
{
    // Far more than a statement needs, and it stops a small file that unpacks into gigabytes.
    private const long MaxPartSize = 64 * 1024 * 1024;

    public static Table Read(byte[] content)
    {
        try
        {
            using var zip = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
            var sheet = zip.Entries
                .Where(e => e.FullName.StartsWith("xl/worksheets/", StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.FullName.Length).ThenBy(e => e.FullName, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault() ?? throw new BankStatementException("The Excel file has no sheet.");
            var shared = zip.GetEntry("xl/sharedStrings.xml") is { } strings
                ? Load(strings).Elements().Where(e => e.Name.LocalName == "si").Select(TextOf).ToArray()
                : [];

            string[]? columns = null;
            var rows = new List<Table.Row>();
            var line = 0;
            foreach (var row in Load(sheet).Descendants().Where(e => e.Name.LocalName == "row"))
            {
                line = (int?)row.Attribute("r") ?? line + 1;
                var values = ValuesOf(row, shared);
                if (values.All(string.IsNullOrWhiteSpace))
                {
                    continue;
                }

                if (columns is null)
                {
                    columns = [.. values.Select(v => v.Trim())];
                }
                else
                {
                    rows.Add(new Table.Row(line, values));
                }
            }

            return new Table(isExcel: true, columns ?? [], rows);
        }
        catch (Exception e) when (e is InvalidDataException or XmlException or FormatException or OverflowException)
        {
            throw new BankStatementException("The Excel file is damaged: " + e.Message, e);
        }
    }

    private static XElement Load(ZipArchiveEntry entry)
    {
        if (entry.Length > MaxPartSize)
        {
            throw new BankStatementException("The Excel file is too large for a bank statement.");
        }

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = MaxPartSize });
        return XElement.Load(reader);
    }

    private static string[] ValuesOf(XElement row, string[] shared)
    {
        var values = new List<string>();
        foreach (var cell in row.Elements().Where(e => e.Name.LocalName == "c"))
        {
            // An empty cell is not in the file, so the column comes from the address of the cell.
            var column = (string?)cell.Attribute("r") is { } address ? ColumnOf(address) : values.Count;
            while (values.Count <= column)
            {
                values.Add("");
            }

            var value = cell.Elements().FirstOrDefault(e => e.Name.LocalName == "v")?.Value ?? "";
            values[column] = (string?)cell.Attribute("t") switch
            {
                "s" => int.Parse(value, CultureInfo.InvariantCulture) is var i && i >= 0 && i < shared.Length ? shared[i] : "",
                "inlineStr" => cell.Elements().Where(e => e.Name.LocalName == "is").Select(TextOf).FirstOrDefault() ?? "",
                _ => value,
            };
        }

        return [.. values];
    }

    private static int ColumnOf(string address)
    {
        var column = 0;
        foreach (var c in address.TakeWhile(char.IsAsciiLetterUpper))
        {
            column = (column * 26) + (c - 'A' + 1);
        }

        // XFD is the last column of Excel.
        return column is > 0 and <= 16384 ? column - 1 : throw new InvalidDataException($"'{address}' is not the address of a cell.");
    }

    // A text can be in parts with their own layout; the phonetic parts (rPh) are not part of it.
    private static string TextOf(XElement element) =>
        string.Concat(element.Descendants().Where(e => e.Name.LocalName == "t" && e.Parent!.Name.LocalName != "rPh").Select(e => e.Value));
}
