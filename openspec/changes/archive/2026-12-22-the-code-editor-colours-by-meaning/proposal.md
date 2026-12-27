## Why

Closes #1123, a part of slice 6 of docs/CODE-EDITOR-PLAN.md (#603, under the code editor's epic #419). The editor
colours a name by how it is written. A capital is a type and a name before a parenthesis is a function, so a property
is drawn as a type and a parameter as nothing at all. A language service knows which is which, and had nowhere to
say it.

## What Changes

For a developer using the SDK, and for the person in the editor it gives them:

- `SemanticTokenProviders` (`ICodeSemanticTokenProvider`, LSP's `semanticTokens`) says what the names of a document
  are, and the editor draws each in the colour of what it is, over the grammar's colours. A place nobody speaks of
  keeps the grammar's.
- The colours stay while a person types. They move with the text until the next answer comes, on the web and on
  Photon alike, so nothing goes back to the grammar's guess for a moment.
- `CodeTokenKind.Parameter` is a kind the theme colours. A theme that answers `Code` from its palette gets it with
  nothing to write, and one that answers its own colours says one more.
- Photon's theme draws a function in a colour of its own. It was the colour of a type, so the two read alike.
- An app that draws an editor of its own drives this from the controller: `Editor.SemanticTokens`.

## Capabilities

### New Capabilities

- `code-semantic-tokens`: what a language service says the names of a document are, when it is asked, how its answer
  is drawn over the grammar's, and how it is kept through edits.

### Modified Capabilities

None. `design-system` already says the shell's theme data carries the colour of every `CodeTokenKind`, the new one
with it.

## Impact

- The code engine gains a session, a provider interface and the token it answers with, all in the contract. The
  vocabulary's `CodeTokenKind` gains a member at its end.
- `CodeEditor` gains `SemanticTokenProviders`.
- Whatever draws the document through its controller has the colours: the editor, and an app's own.
- `PhotonTheme` answers `Code` itself. An app on Photon's theme sees its functions change colour.
- An editor given no provider draws and asks what it did before.
