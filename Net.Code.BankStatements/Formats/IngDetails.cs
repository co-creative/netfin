using System.Text.RegularExpressions;

namespace Net.Code.BankStatements.Formats;

/// <summary>
/// Finds the other party and the message in the text of ING. ING writes the same facts in several ways, in the
/// description or in the details, so each fact is looked up on its own instead of recognising every kind of transaction.
/// </summary>
internal static partial class IngDetails
{
    public static (string? Name, string? Account, PostalAddress? Address, string? Message) Parse(string description, string details)
    {
        var party = Party(description);
        if (party.Name is null || party.Address is null)
        {
            var more = Party(details);
            party = (party.Name ?? more.Name, party.Account ?? more.Account, party.Address ?? more.Address);
        }

        return (party.Name, party.Account, party.Address, MessageIn(details) ?? MessageIn(description));
    }

    private static (string? Name, string? Account, PostalAddress? Address) Party(string text)
    {
        // "Naar: NAME - BE12..."
        if (NameDashAccount().Match(text) is { Success: true } inline)
        {
            return (CleanName(inline.Groups["name"].Value), Values.Account(inline.Groups["account"].Value), null);
        }

        // "Van: NAME   STREET 1   3500   CITY   België   IBAN: BE12..."
        if (NameThenAccount().Match(text) is { Success: true } block)
        {
            return NameAndAddress(block);
        }

        // "Betalingsopdracht:   Opdrachtgever:   IBAN: BE12...   NAME   STREET 1   3500   CITY   Mededeling: ..."
        if (AccountThenName().Match(text) is { Success: true } order)
        {
            return NameAndAddress(order);
        }

        // "debiteren wij uw rekening voor: NAME   Identificatienr: ...   Rekening: BE12..."
        if (DirectDebit().Match(text) is { Success: true } debit)
        {
            return (CleanName(debit.Groups["name"].Value), Values.Account(AccountLabel().Match(text) is { Success: true } a ? a.Groups["account"].Value : null), null);
        }

        // "Naam begunstigde : NAME   Rekening begunstigde : BE12 ..."
        if (LabelledName().Match(text) is { Success: true } labelled)
        {
            var account = LabelledAccount().Match(text);
            return (CleanName(labelled.Groups["name"].Value), account.Success ? Values.Account(account.Groups["account"].Value) : null, null);
        }

        // "07/04/25 - 15.30 uur - SHOP - CITY - BEL   Kaartnummer ..."
        if (Card().Match(text) is { Success: true } card)
        {
            return (CleanName(card.Groups["name"].Value), null, null);
        }

        // "Betaling ACC 539-0075470-34 1234567 123 NAME        0"
        return AccountPayment().Match(text) is { Success: true } payment ? (CleanName(payment.Groups["name"].Value), null, null) : (null, null, null);
    }

    private static (string? Name, string? Account, PostalAddress? Address) NameAndAddress(Match match)
    {
        var parts = Columns().Split(match.Groups["block"].Value.Trim());
        var (name, address) = parts.Length > 1
            ? (parts[0], Addresses.Parse(string.Join(' ', parts[1..])))
            : Addresses.Split(parts[0]);
        return (CleanName(name), Values.Account(match.Groups["account"].Value), address);
    }

    private static string? MessageIn(string text) =>
        Message().Match(text) is { Success: true } m && Values.Clean(m.Groups["message"].Value) is { } message ? message : null;

    private static string? CleanName(string? name) => Values.Clean(name)?.TrimEnd('-', ' ') is { Length: > 0 } clean ? clean : null;

    private const string Labels = @"(?:Naar|Van|Vers|De|Ten gunste van|En faveur de)\s?:";

    [GeneratedRegex(@"\b" + Labels + @"\s*(?<name>[^:]+?)\s+-\s*(?<account>[A-Z]{2}\d{2}[A-Z0-9]{11,30})\b", RegexOptions.IgnoreCase)]
    private static partial Regex NameDashAccount();

    [GeneratedRegex(@"\b" + Labels + @"\s*(?<block>[^:]+?)\s+IBAN\s?:\s*(?<account>[A-Z]{2}\d{2}[A-Z0-9]{11,30})\b", RegexOptions.IgnoreCase)]
    private static partial Regex NameThenAccount();

    [GeneratedRegex(@"\bBetalingsopdracht\s?:\s*(?:Opdrachtgever|Begunstigde)\s?:\s*IBAN\s?:\s*(?<account>[A-Z]{2}\d{2}[A-Z0-9]{11,30})\s+(?<block>[^:]+?)\s*(?=(?:Mededeling|Referentie opdrachtgever|Uiteindelijke \w+|Persoonlijke info)\s?:|$)", RegexOptions.IgnoreCase)]
    private static partial Regex AccountThenName();

    [GeneratedRegex(@"debiteren wij uw rekening voor\s?:\s*(?<name>.+?)\s*(?:Identificatie\w*\s?:|Rekening\s?:|Mededeling\s?:|$)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex DirectDebit();

    [GeneratedRegex(@"\bRekening\s?:\s*(?<account>[A-Z]{2}\d{2}[A-Z0-9]{11,30})\b", RegexOptions.IgnoreCase)]
    private static partial Regex AccountLabel();

    // Statements of Record Bank, which became part of ING.
    [GeneratedRegex(@"\bNaam (?:begunstigde|opdrachtgever|schuldeiser)\s?:\s*(?<name>.+?)\s*(?=\s(?:Rekening|BIC-code|Adres|Identificatie|Contractnummer|Betalingstype|Mededeling|Referentie|Reden)\b[^:]*:|$)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex LabelledName();

    [GeneratedRegex(@"\bRekening (?:begunstigde|opdrachtgever|schuldeiser)\s?:\s*(?<account>[A-Z]{2}\d{2}(?: ?[A-Z0-9]{4})+(?: ?\d{1,3}\b)?)", RegexOptions.IgnoreCase)]
    private static partial Regex LabelledAccount();

    [GeneratedRegex(@"\b\d{1,2}/\d{1,2}(?:/\d{2,4})?\s*[-,]\s*\d{1,2}[.:]\d{2}\s+uur\s*[-,]\s*(?<name>.+?)\s*(?:\s-\s|\s-?\s*Kaartnummer\b|$)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Card();

    [GeneratedRegex(@"\bACC\s+\d{3}-\d{7}-\d{2}\s+\d+\s+\d+\s+(?<name>\D+?)\s+\d+\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex AccountPayment();

    // The message is the last thing the payer wrote; "Persoonlijke info" is a reference that the payer's bank added.
    [GeneratedRegex(@"\bMededeling\s?:\s*(?<message>.+?)\s*(?:Persoonlijke info\s?:|$)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Message();

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex Columns();
}
