namespace Net.Code.BankStatements;

/// <summary>One transaction of a bank statement, in the same form for every bank.</summary>
public sealed record BankTransaction
{
    /// <summary>The account the statement is about: an IBAN without spaces when the file has a valid one, otherwise the text of the file.</summary>
    public required string Account { get; init; }

    /// <summary>
    /// The bank's own number for the transaction. It stays the same in every export, so <see cref="Account"/> and this
    /// value together tell whether a transaction was read before.
    /// </summary>
    public required string Reference { get; init; }

    /// <summary>The day the bank booked the transaction.</summary>
    public required DateOnly BookingDate { get; init; }

    /// <summary>The day from which the amount counts for the balance.</summary>
    public required DateOnly ValueDate { get; init; }

    /// <summary>The amount: negative when money leaves the account.</summary>
    public required decimal Amount { get; init; }

    /// <summary>The currency of <see cref="Amount"/>, for example <c>EUR</c>.</summary>
    public required string Currency { get; init; }

    /// <summary>The account of the other party, in the form of <see cref="Account"/>, or null when the file doesn't have it.</summary>
    public string? CounterpartyAccount { get; init; }

    /// <summary>The name of the other party, or null when the file doesn't have it.</summary>
    public string? CounterpartyName { get; init; }

    /// <summary>The address of the other party, or null when the file doesn't have it.</summary>
    public PostalAddress? CounterpartyAddress { get; init; }

    /// <summary>What the payer wrote, or null when there is no message.</summary>
    public string? Message { get; init; }

    /// <summary>The bank's description of the transaction, or of its kind.</summary>
    public required string Description { get; init; }

    /// <summary>The bank's complete text about the transaction, as it is in the file, or null when the file has none.</summary>
    public string? Details { get; init; }
}
