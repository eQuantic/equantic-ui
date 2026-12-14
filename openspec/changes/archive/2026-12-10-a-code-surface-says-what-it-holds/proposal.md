# Proposal

Closes #1078, a sub-issue of the epic #981 (a grid that stands beside Excel and Google Sheets). It was raised
by Copilot's last round on #1072 and split out of slice 2b (#1081) with Edgar on 2026-10-26.

## Why

Since the issue was filed, half of it landed elsewhere: a code surface's model says what a reader hears it hold
(`ICodeSurfaceModel.Reading`, #1333), so the name box reads its address and the formula bar the active cell's
value on both targets; and Photon's semantics carries a field's invalid state (#2004) and description
(#2132), which the macOS, Android, iOS and Windows shells each say in their own words. What is left is the
other half. A code surface cannot say it is invalid, nor why: `CodeSurface` has neither, unlike a
`TextEntry`. So a Go To that names nothing (`B0`, then Enter) still only reddens the name box's border: the
box is not invalid to a reader, no message exists, and nothing is said.

## What Changes

- **A code surface can be invalid, and say why.** `CodeSurface` gains `Invalid` and `Description`, with the
  meaning a `TextEntry` gives them. On the web the door carries `aria-invalid` and an `aria-describedby` to
  a hidden twin of the description, the text entry's own mechanism, on the server's first pass and in the
  runtime alike. On Photon the code field's node carries both, which every shell already says.
- **A Go To that names nothing says so.** The name box shows a small balloon under itself, in the theme's
  destructive colors, saying the reference is not valid in the page's culture (`SdkStrings.InvalidReference`:
  English, Portuguese and Spanish, as Excel's "Reference isn't valid"). The box is invalid and described by
  the same words, and the words are announced once, politely, on every target. The balloon goes, and the
  box stops being invalid, where its red border goes today: when its text changes, on Escape, and when Enter
  goes to a reference.
- **Not in this change.** Photon's semantics carries a field's value and not where the caret stands in it;
  that is a change to every shell, filed as its own issue (Edgar, 2026-12-10).
- **No break.** Every addition is optional.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `screen-reader-parity`: a code surface, like a text field, says it is invalid as its state and is described
  by its description, on every target.
- `spreadsheet`: a Go To that names nothing marks the name box invalid and says why, seen and heard.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`, contract): `CodeSurface.Invalid` and `CodeSurface.Description`,
  declared in `PublicAPI.Unshipped.txt`, and the `UI.CodeSurface` factory's optional tail reaches both, as every
  factory reaches its node's knobs (#2155); the runtime's node twins.
- **Web realizer**: `WebLoweringVisitor.LowerCodeSurface` and the runtime's `lowerCodeSurface` write the state
  and the description twin.
- **Photon**: `SemanticsVisitor.Visit(CodeSurface)`. The shells are untouched: each already reads a node's
  invalid state and description.
- **Components**: `NameBox` (`eQuantic.UI.Spreadsheets`) draws the balloon and sets both; `SdkStrings` gains
  `InvalidReference` in four resource files, and its generated TypeScript twin follows. The transpiled
  `NameBox` and `UI` twins are regenerated.
- **Developer surface**: unchanged.
- **Documentation**: the wiki's Components page (the name box) in its five languages; a ledger entry under
  `docs/ledger/`.
