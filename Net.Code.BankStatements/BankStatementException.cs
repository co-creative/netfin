namespace Net.Code.BankStatements;

/// <summary>The file is not a bank statement that can be read, or a line in it is wrong.</summary>
public sealed class BankStatementException : Exception
{
    /// <summary>Creates the exception without a message of its own.</summary>
    public BankStatementException()
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">What is wrong.</param>
    public BankStatementException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and its cause.</summary>
    /// <param name="message">What is wrong.</param>
    /// <param name="innerException">The cause.</param>
    public BankStatementException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>The number of the row that is wrong, where the header is row 1, or null when it is about the file.</summary>
    public int? Line { get; init; }
}
