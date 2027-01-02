# A message fits the phone it is read on

Issue [#3442](https://github.com/eQuantic/equantic-ui/issues/3442), under [#313](https://github.com/eQuantic/equantic-ui/issues/313).

## Why

Measured in a browser with `0.3.0-preview.5`, on a message with a band, a heading, a quoted box, a button and a list of names and values:

- On a phone of 390 px the page is 624 px wide, and the reader scrolls sideways. The sheet says `width: 600px; max-width: 100%`, and a
  browser resolves that percentage against a cell that grows with its content, so it limits nothing.
- A word of 60 characters, an address, pushes the sheet to 583 px on that phone even once the sheet is held.
- A 60 by 60 box is drawn 488 by 60, an empty 18 by 18 one is not drawn, and a text takes no ink from the box around it: an email wrote
  no size and no foreground ([#2556](https://github.com/eQuantic/equantic-ui/issues/2556)).
- A band of the brand's colour cannot reach the sheet's edge, `<title>` is empty, and the picture a message carries (`cid:`) is refused.
- The plain text says `ana@example.com (mailto:ana@example.com)`, and reads out what its author kept from a screen reader.

## What Changes

- A message is as wide as the screen up to 600 px, and a word longer than the sheet breaks. Outlook on Windows keeps its 600.
- A box keeps its `Width`, `Height`, `AspectRatio` and their bounds, as far as a table can, and its `Foreground` reaches the text in it.
- A box, and an image drawn in its file's own shape, is never wider than the sheet.
- `EmailRenderer.Render` takes the message's `title` and the sheet's `padding`. An image's address may be a `cid:`.
- The plain text says an address once and leaves out what `excludeFromSemantics` does.

## Impact

- `eQuantic.UI.Email` only. The two parameters are optional, so a call compiles as it is.
- **What an app sees change**: a box that stated a size, drawn as wide as the sheet until now, takes it, and a text inside a box with a
  `Foreground` takes that ink.
- `email-realizer`: five requirements added, one modified. Seven lines leave the email's style baseline, and `BoxStyle.MaxHeight` stays with the
  reason no table can answer it.
- Not here: whatever needs a `<style>` block, the dark side of a message and a smaller padding on a phone. The realizer writes none.
