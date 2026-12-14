# Tasks

## 1. The culture's data is a linked file

- [ ] 1.1 `ShellResources`: a resource per named format culture, `culture.<name>.<hash>.js`, that sets
      `window.__EQ_CULTURE_FORMAT__ = { name, format }`; `Find` answers it for a culture .NET knows when the hash is the
      file's, and nothing otherwise
- [ ] 1.2 `CultureBridge.BuildCultureData` writes no `format`; the shell's template links the culture's script after
      the content and before the boot module, with the request's nonce
- [ ] 1.3 Boot installs `__EQ_CULTURE_FORMAT__` when `__EQ_CULTURE__` carries no `format` and the names match

## 2. Held by tests

- [ ] 2.1 A page in pt-BR carries no format data and links the file, which holds pt-BR's format and is answered
      `immutable`; a wrong hash and an unknown culture are not found; another instance answers the address
- [ ] 2.2 The guard fails when a named culture's format data is back in a document
- [ ] 2.3 `DocumentBudgetTests` re-recorded, its diff read; `FirstPaintTests` still passes

## 3. Proved against the real thing

- [ ] 3.1 A page in a named culture hydrates in a browser and writes its numbers and dates as the server wrote them, with
      the data from the file; the document measured before and after
- [ ] 3.2 The ledger entry, and the wiki where it says the culture's data rides the document
