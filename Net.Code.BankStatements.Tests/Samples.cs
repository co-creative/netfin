using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace Net.Code.BankStatements.Tests;

/// <summary>Made-up statements. The names, addresses and account numbers in the tests don't belong to anyone.</summary>
internal static class Samples
{
    public const string Account = "BE71096123456769";
    public const string Other = "BE68539007547034";

    public const string IngHeader = "Rekeningnummer;Naam van de rekening;Rekening tegenpartij;Omzetnummer;Boekingsdatum;Valutadatum;Bedrag;Munteenheid;Omschrijving;Detail van de omzet;Bericht";
    public const string IngEnglishHeader = "Account Number;Account Name;Counterparty account;Entry number;Booking date;Value date;Amount;Currency;Description;Entry Details;Message";
    public const string FortisHeader = "Volgnummer;Uitvoeringsdatum;Valutadatum;Bedrag;Valuta rekening;Rekeningnummer;Type verrichting;Tegenpartij;Naam van de tegenpartij;Mededeling;Details;Status;Reden van weigering";
    public static readonly string[] ArgentaHeader = ["Rekening", "Boekdatum", "Valutadatum", "Referentie", "Beschrijving", "Bedrag", "Munt", "Verrichtingsdatum", "Rekening tegenpartij", "Naam tegenpartij", "Mededeling"];

    public static BankStatement Csv(params string[] lines) => Read(Encoding.UTF8.GetBytes(string.Join("\r\n", lines)));

    public static BankStatement Read(byte[] content)
    {
        using var stream = new MemoryStream(content);
        return BankStatement.Read(stream);
    }

    public static string IngLine(string description, string details = "", string amount = "-12,50", string notice = "", string other = "", string number = "12") =>
        $"{Account};JAN VOORBEELD;{other};{number};02/01/2026;31/12/2025;{amount};EUR;{description};{details};{notice}";

    public static BankTransaction Ing(string description, string details = "", string other = "") =>
        Csv(IngHeader, IngLine(description, details, other: other)).Transactions.Single();

    /// <summary>An .xlsx file. A number becomes a number cell, null no cell at all, and a string a shared or an inline string.</summary>
    public static byte[] Excel(bool sharedStrings, params object?[][] rows)
    {
        var shared = new List<string>();
        var sheet = new StringBuilder("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
        for (var r = 0; r < rows.Length; r++)
        {
            sheet.Append(CultureInfo.InvariantCulture, $"<row r=\"{r + 1}\">");
            for (var c = 0; c < rows[r].Length; c++)
            {
                var address = $"{(char)('A' + c)}{r + 1}";
                switch (rows[r][c])
                {
                    case null:
                        break;
                    case string text when sharedStrings:
                        shared.Add(text);
                        sheet.Append(CultureInfo.InvariantCulture, $"<c r=\"{address}\" t=\"s\"><v>{shared.Count - 1}</v></c>");
                        break;
                    case string text:
                        sheet.Append(CultureInfo.InvariantCulture, $"<c r=\"{address}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(text)}</t></is></c>");
                        break;
                    case var number:
                        sheet.Append(CultureInfo.InvariantCulture, $"<c r=\"{address}\"><v>{number}</v></c>");
                        break;
                }
            }

            sheet.Append("</row>");
        }

        sheet.Append("</sheetData></worksheet>");
        using var file = new MemoryStream();
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "xl/worksheets/sheet1.xml", sheet.ToString());
            if (sharedStrings)
            {
                Write(zip, "xl/sharedStrings.xml", "<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" + string.Concat(shared.Select(s => $"<si><r><t>{SecurityElement.Escape(s)}</t></r></si>")) + "</sst>");
            }
        }

        return file.ToArray();
    }

    private static void Write(ZipArchive zip, string name, string text)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open());
        writer.Write(text);
    }
}
