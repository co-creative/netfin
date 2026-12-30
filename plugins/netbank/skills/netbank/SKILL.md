---
name: netbank
description: "Use when writing, reviewing or fixing C# code that uses Net.Code.BankStatements. Gives the call for each task, the rules to follow, and the fix for each error."
---

<!-- Generated from docs/FOR_AGENTS.md by: dotnet run --project Net.Code.BankStatements.Site -- docs --skill plugins/netbank/skills/netbank/SKILL.md. Do not edit. -->

# For agents

Use `Net.Code.BankStatements` to read the statement files of ING Belgium (CSV), BNP Paribas Fortis (CSV) and Argenta (.xlsx).

## The call for each task

| Task | Call |
|---|---|
| Read a file | `BankStatement.ReadFile(path)` |
| Read an open stream | `BankStatement.Read(stream)` |
| Read an upload in Blazor | `await BankStatement.ReadAsync(stream, cancellationToken)` |
| The transactions | `statement.Transactions`, a list of `BankTransaction` |
| Lines that were left out | `statement.Skipped`, each with `Line`, `Reason` and `Text` |

## Rules

1. **Don't choose the bank yourself.** The library recognises it from the columns; `statement.Format` says which it is.
2. **Skip duplicates with `(Account, Reference)`.** Don't compare date and amount: two equal payments on one day are possible.
3. **`Amount` is negative when money leaves the account.** Don't change the sign.
4. **Expect null** in `CounterpartyName`, `CounterpartyAccount`, `CounterpartyAddress`, `Message` and `Details`.
5. **Show `Skipped` to the user**; don't ignore it.

## Errors

| Message | Fix |
|---|---|
| `This is not a statement of a bank that can be read` | The bank, the kind of file or the language of the columns isn't supported. |
| `Row 3: 'Bedrag' is not an amount: ...` | The line was changed after the download. Download the file again. |
| `The Excel file is damaged` | Save the original again; a password-protected file can't be read. |

The fields are described in [Reading statements](references/USING.md).
