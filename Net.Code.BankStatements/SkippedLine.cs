namespace Net.Code.BankStatements;

/// <summary>A line of the file that is not a transaction.</summary>
/// <param name="Line">The number of the row, where the header is row 1.</param>
/// <param name="Reason">Why it is not a transaction.</param>
/// <param name="Text">What the bank says on that line.</param>
public sealed record SkippedLine(int Line, SkipReason Reason, string Text);

/// <summary>Why a line is not a transaction.</summary>
public enum SkipReason
{
    /// <summary>A notice from the bank, without an amount.</summary>
    Notice,

    /// <summary>A payment that the bank refused, so no money moved.</summary>
    Refused,

    /// <summary>A payment that the bank hasn't given a number yet. It is a transaction in a later export.</summary>
    Pending,
}
