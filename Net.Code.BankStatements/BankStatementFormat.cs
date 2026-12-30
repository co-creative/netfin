namespace Net.Code.BankStatements;

/// <summary>The kinds of files that can be read.</summary>
public enum BankStatementFormat
{
    /// <summary>The CSV export of ING Belgium.</summary>
    IngCsv,

    /// <summary>The CSV export of BNP Paribas Fortis.</summary>
    BnpParibasFortisCsv,

    /// <summary>The Excel export (.xlsx) of Argenta.</summary>
    ArgentaExcel,
}
