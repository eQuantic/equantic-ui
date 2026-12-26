## Why

Closes #2262, a sub-issue of #2180 (Photon tells a reader where a field's caret stands).

A code surface hands a reader the lines around its caret, ten on each side, and counts its selection in them. In a
document longer than that the lines are others after every move, and nothing says so:

- **Android.** TalkBack speaks what the caret moved over from two places in one text: where it was told the caret stood
  last, and where it is told it stands now. The two were counted in two different texts, so a caret that moved down a line
  read a piece of another one, or nothing.
- **Windows.** A span a UI Automation client holds is two offsets in the field's text. It pointed at other text after each
  move, and each move was reported as a change of the field's text and of its value.

The bridge also guessed which change of the lines was an edit: only one that ended at the caret. An edit elsewhere, as a
replacement everywhere makes one, was never told.

## What Changes

For a developer nothing in their code changes: a `CodeEditor` in a Photon app is read on Android and on Windows as those
systems' own editors are.

- `ICodeSurfaceModel` gains `ReadWhole()`, beside `Reading`: a `WholeReading`, the whole text, where the selection stands in
  it, and which spans of it no row draws, as the lines a fold hides. It never crosses to the browser.
- `SemanticNode` gains `Whole`, that reading, when its value is only a part of it or a line of it is not drawn.
- **Android** tells an edit and a move over the whole text, up to 32,000 code units, which is what lets the events of two
  keystrokes cross together. Past that it hands a page of the text, which stands still while the caret moves inside it, and
  it tells where the caret stood again when the page turns. A move over a fold is heard as what is drawn between its two places.
- **Windows** reads the document, its spans and the value from the whole text, so a move raises the selection's event alone,
  and a span held keeps its text. The lines around the caret are what the field says it shows.
- macOS, iOS, the testers and the web keep the lines around the caret, which is what VoiceOver reads aloud on landing.
- On Android a node with a value and no caret (a slider, a combobox, a field nobody is editing) says its value again. Since
  0.3.0-preview.1 it also carried its name as a content description, which a reader speaks in place of the value. A field
  says its value as its text and its name as its hint, and any other control its name and then its value as its state.

The parts it reaches: the vocabulary's contracts, the code and sheet engines' models, the Photon host's semantics, and the
Android and Windows shells. eqc, the runtime and the web realizer do not move.

**The public surface moves.** `ICodeSurfaceModel` has one more member, `SemanticNode`'s constructor and `Deconstruct` take one
more, and `FieldEdits.Edited` goes, replaced by `FieldReading.Between`. An app that implements `ICodeSurfaceModel` itself meets
CS0535 and answers `ReadWhole` with its whole text, or with `WholeReading.Of(Reading)` when that is all there is. The developer surface does
not move.

It follows `docs/PRINCIPLES.md`'s rule that the structural fix beats the patch: nothing slides, so nothing has to say it slid.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `native-accessibility`: what a field's node says beside its value, and what Android's and Windows' readers are handed and
  told of a code field.

## Impact

A reader that listens costs one join of the document for each edit, in the model that holds it, and none for a move. Without a
reader nothing is read. No golden moves, since nothing is drawn differently.
