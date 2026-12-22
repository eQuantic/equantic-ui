- **2026-12-22 · The code editor draws a name in the colour of what it is**: the editor coloured a name by how it is
  written, so a property was drawn as a type and a parameter as nothing at all, though the language service of an IDE
  built on the SDK knows which is which. The service is asked when a document opens and 300 ms after an edit, and what it
  says is laid over the grammar's colours. It is a session a test drives with no screen (`CodeSemanticTokens`), shaped
  after LSP's `semanticTokens`. The other sessions drop an answer that comes late, and here that would leave a slow
  service with nothing to show for as long as somebody types, so the answer is moved through what was typed meanwhile and
  the text is asked about again. A parameter is a kind a theme colours (`CodeTokenKind.Parameter`), out of its palette
  when it says nothing. `PhotonTheme` drew a function in the colour of a type, which made the two read alike, and each
  has a colour of its own now. 120 seeded sessions over Roslyn's own names for a file of the engine draw the same on both
  sides ([#1123](https://github.com/eQuantic/equantic-ui/issues/1123)). Proposed and archived through OpenSpec
  (`openspec/specs/code-semantic-tokens`).
