# Proposal

Closes #3401, a Bug.

## Why

On Windows a text with spans drew its words with no space between them, and a field's caret stood still after a space until
the letter after it came. The layout of a text with runs asks its measurer for the gap between two words as the width of a
lone space, and a caret stands after the text before it, which may end in one. `DirectWriteTextService` read every line
without the whitespace it ends with, so both answers were nothing: "one house, two men and a son" in three runs was 178.5 dp
wide, and 203.2 in one. CoreText's service and the stand-in charge the space, the stand-in since #285.

A word broken inside a text with runs (#2912) met it in CI: what the spaces before a word leave it is counted from the same
answer, so on Windows a line that should have been cut was not.

## Prior art

- **Flutter** lays the whole tree of inline spans out as one paragraph (`TextPainter` over `dart:ui`'s `Paragraph`), so no gap
  between two words is measured alone, and a caret asks that paragraph for the place of an offset.
- **DirectWrite** answers both, `width` and `widthIncludingTrailingWhitespace`, and leaves the choice to its caller.
- **.NET MAUI** on Windows hands its spans to WinUI's `TextBlock`, one paragraph to DirectWrite too.

Photon lays runs out word by word, so its measurers owe the lone space's advance, and the rule the stand-in follows is the
one a caret needs: the spaces a wrap falls on take no room, and those that end a paragraph take theirs.

## What Changes

- **DirectWrite's service charges the spaces a paragraph ends with**, up to the room of its line, in a line it wraps and in
  one it cuts. The spaces a wrap falls on are out of the width, as they were.
- The rule is stated for every measurer, and one contract test holds each one a machine hosts to it.

No signature moves.

## Impact

`src/eQuantic.UI.Native.Shell.Windows/Graphics/DirectWriteTextService.cs`. Only the native track on Windows.
