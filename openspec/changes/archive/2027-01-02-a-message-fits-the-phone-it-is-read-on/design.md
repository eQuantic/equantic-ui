## Prior art

Read on 2027-01-02. `docs/PRIOR-ART.md` had no area for a message: this change adds it.

**Flutter** renders no email, and no row of `docs/FLUTTER-PARITY.md` is about one. What it does decide is what a size means: a
`Container` of a width and a height is that size, padding and border inside it, held to its parent's constraints, so one wider than its
parent takes the parent's width. A message's box follows it.

**Blazor** renders a component to an HTML string outside a request (`HtmlRenderer`), and its documentation names email content as a reason to.
What comes out is the page's own markup: no table, no width, nothing for Word's engine. The app writes all of that by hand.
**.NET MAUI** hands a message to the phone's mail app (`IEmail.ComposeAsync`), and its documentation advises plain text, since not every
client on Android takes HTML.

Two tools whose whole work is the message were read as well, because the three above do not do it:

- **MJML** holds its body at 600 px. A section is a `<div>` of `max-width: 600px`, and beside it a table of 600 inside a conditional comment that
  only Word's engine reads. Its column breaks words with `word-break: break-word`. What it costs is that the markup is written twice.
- **React Email**'s `Container` is one table of `width="100%"` and `max-width: 37.5em`. It fits a phone, and Word's engine, which reads
  no `max-width`, makes it as wide as the window.

What each client reads is from <https://www.caniemail.com> (`table-layout`, `max-width`, `width`, `height`, `min-width`, `min-height`, `word-break`,
`overflow-wrap`) and Gmail's own list, <https://developers.google.com/gmail/design/css>. `table-layout` is read by Gmail, Apple Mail,
Yahoo and Outlook.com, and not by Outlook on Windows.

## Decisions

- **The table around the sheet is laid out by its width, not by its content** (`table-layout: fixed; width: 100%`). Its cell is then as wide
  as the screen, and the sheet's `max-width: 100%` is a width at last. The sheet still states 600 in its attribute and its style, so Word's
  engine, which reads neither `table-layout` nor `max-width`, draws what it drew. MJML's answer needs the sheet written twice, and React Email's
  gives up Outlook's 600. This one is two declarations on a table that was there. The tables of the whole width inside the sheet are laid out the
  same way, or a wide box meets the same defect one level down. In a row or a link the width is the content's own, and they stay as they were.
- **A word breaks in the sheet, and not in a row with two cells to share.** `overflow-wrap: anywhere` lets a cell be one letter wide, and a browser
  shares a row by what its cells can be made to. Two texts side by side then broke the short one to give the long one room. Where more
  than one child states no width, or the sized ones leave less than 80 px of the narrowest phone, the words of that row stay whole, as they
  were. Both properties are written, because Gmail reads
  `word-break` and strips `overflow-wrap`.
- **A box's size is its table's, and its minimum height its cell's.** A table's width and height include the padding and the border, which is what a
  size means on every target. CSS leaves `min-height` on a table undefined, as it does `max-height`, while a cell's `height` is a minimum
  already, of its content alone: what surrounds the content is taken out of it.
- **`MaxHeight` caps the height a box states and never what it holds.** CSS leaves `max-height` on a table undefined (CSS 2.1, 10.7), and a table
  is never shorter than its rows. The baseline keeps the line, with that reason.
- **A box wider than the sheet takes the sheet's width**, as in Flutter, and not in a row, where a percentage is of a cell that is itself
  measured by the box.
- **An image gives way only in its file's own shape, and not in a row.** With `height: auto` a picture drawn in another shape would change shape, and one
  whose shape nobody stated could. In a row a cell would rather shrink its picture than break the words beside it.
- **`cid:` is an image's address and never a link's.** RFC 2392 names a part of the same message. Attaching the part is the app's, as
  delivery is.
- **The plain text asks `ExcludeFromSemantics`**, the question a screen reader asks: both read the message to somebody who sees no picture.

## Risks / Trade-offs

- In a row, a word longer than the phone still pushes the sheet when its words stay whole, and so do sized children that are together wider
  than the phone.
- How much room a row has is counted on a phone of 320 with the sheet's own 24 of padding, since nothing is measured when a message is
  written: a row deep inside padded boxes has less.
- Word's engine reads none of the bounds, so a box of `MaxWidth` is as wide as its place there, as every box was.
- No real client was sent a message here. What is measured is Chrome, and what is claimed of a client is its documentation.
