namespace Net.Code.BankStatements;

/// <summary>A Belgian postal address, as a bank prints it with a transfer.</summary>
/// <param name="Street">The street and the house number.</param>
/// <param name="PostalCode">The postal code.</param>
/// <param name="City">The city.</param>
public sealed record PostalAddress(string Street, string PostalCode, string City);
