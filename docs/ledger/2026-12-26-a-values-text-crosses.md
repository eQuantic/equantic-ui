- **2026-12-26 · A cell's text a page loaded on the server is there in the browser**: `SheetValue` kept its text in a
  private field that no name of the wire fills, so a text arrived with its kind and no characters, in a field, in a list,
  inside a step of a sheet and from a Server Action. The text is a property's own store now, with a private setter the
  browser fills. The guard that reads the contract's classes for what they keep in private (#2948) reads its structs and
  records too, and the few that keep more are listed with what brings each back,
  or why no page loads it ([#3001](https://github.com/eQuantic/equantic-ui/issues/3001)). Proposed and archived through OpenSpec
  (`openspec/specs/hydration-contract`).
