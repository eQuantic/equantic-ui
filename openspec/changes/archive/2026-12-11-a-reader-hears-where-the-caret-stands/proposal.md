# Proposal

Part of #2180, a Bug under #2069 (The transpiler's fences hold on every path, part six). This change adds the vocabulary, the host and Windows. Android, macOS and iOS each read the same node in their own words, and #2180 stays open for them.

## Why

A code surface hands a reader its text and where the selection stands (`ICodeSurfaceModel.Reading`, `TextReading`'s anchor and focus), and the web writes both: the door's value and its selection range. Photon wrote only the text. `SemanticNode` had no selection, and a `TextEntry`'s caret lived in the host's editing state alone. So a reader heard a field's text, but not where its caret was, and moving the caret said nothing.

On Windows nothing could carry it anyway. The UI Automation bridge offered `Value` for a field, and no `Text` pattern, so Narrator had no range to read a caret's move through.

## What Changes

- **Vocabulary:** `SemanticNode` gains `Selection`, a `TextSelection(Anchor, Focus)` in UTF-16 code units of the node's `Value`. It is `[ServerOnly]`, like the node. Flutter calls it the semantics node's `textSelection`.
- **Host:** a code surface's node carries its model's `Reading` selection, whether or not it has the keyboard. The field being edited carries the host's caret and anchor, added in `PhotonHost.Semantics()`, the one place that knows them. A field nobody is editing has none.
- **A password field's value is its dots:** every shell was handed the secret as the node's value, and the text pattern would read it by the character and search it. The node now holds the dots the field draws, one for each code unit, as the web hands a reader a password input's value, so the caret still counts in them.
- **Windows:** a field and a code surface offer UI Automation's `Text` pattern.
  - `ITextProvider` gives the document range and the selection (one range, the caret's range of nothing when nothing is selected), and answers `RangeFromPoint` with that caret.
  - `ITextRangeProvider` reads a span's text and expands or moves it by character (a grapheme), word, line, paragraph and document. It compares and moves endpoints, finds text, and selects through the host's editing value, putting the keyboard on the field first.
  - Read-only is its one known attribute. Every other attribute answers UI Automation's not-supported value, and a range reports no rectangles.
  - The tree raises `TextSelectionChanged` when a field's selection moves and `TextChanged` when its text does, on top of the property events it already raised.
- **Break:** `SemanticNode`'s constructor and `Deconstruct` take one more parameter, appended. The old shapes are retired (`*REMOVED*`). A caller that names its arguments, as every one in this repository does, compiles as before.

## Capabilities

### Modified Capabilities

- `native-accessibility`: a field's node says where its selection stands, and Narrator reads it through the text pattern.

## Impact

- **Code:** `eQuantic.UI.Primitives` (`TextSelection`, `SemanticNode.Selection`), `eQuantic.UI.Native.Components` (the host and the semantics visitor), and `eQuantic.UI.Native.Shell.Windows`'s UI Automation bridge.
- **Docs:** the wiki's Photon page gains a marked subsection in its five languages.
- **Principles:** 4 (one node, read by every shell), 5 (`TextSelection` is Flutter's word, which no target owns), 6 (Flutter's `textSelection`), and 9 (the COM slots are held by a real UI Automation client calling each one).
