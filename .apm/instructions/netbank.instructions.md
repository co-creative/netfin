---
description: Rules specific to netbank, Net.Code.BankStatements (owned by this repository; compiled into AGENTS.md with the library rules)
applyTo: "**"
---

# netbank (Net.Code.BankStatements)

Reads bank statement exports into one transaction type for .NET. Package `Net.Code.BankStatements` on nuget.org; repository `co-creative/netbank`.

## Repository

- Library: `Net.Code.BankStatements` (`net10.0`).
- Tests (TUnit on Microsoft.Testing.Platform): `Net.Code.BankStatements.Tests`. `DocumentationSnippetTests` compiles every
  ```` ```csharp ```` block in `docs/` and runs those that state their output in `// ...` comments after a
  `Console.WriteLine`; mark an excerpt ```` ```csharp fragment ````. `AgentSkillTests` compares the agent skill with
  `docs/FOR_AGENTS.md`.
- Playground: `Net.Code.BankStatements.Playground` (Blazor WebAssembly). It uses the site's stylesheet and script (`../assets/`), so
  run it on the built site (`kit site`), whose header fills the `<!-- site:header -->` block of `wwwroot/index.html`.
- Site host: `Net.Code.BankStatements.Site` (`DocSite.Run`).

## Rules

- A page in `docs/` with the comment `<!-- kit:unwritten -->` still has to be written; `kit release` refuses while there is one. Remove
  the comment and the note below it when the page is done.
