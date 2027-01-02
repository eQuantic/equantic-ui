## 1. The sheet

- [x] 1.1 The sheet is as wide as the screen up to 600 px, measured in a browser at 320, 390 and 1280, and states its 600 to Word's engine
- [x] 1.2 A word longer than the sheet breaks, and a short one beside a long sentence does not
- [x] 1.3 `EmailRenderer.Render` takes `title` and `padding`

## 2. What is in it

- [x] 2.1 A box keeps its width, its height, its aspect and their bounds, and its foreground reaches the text in it
- [x] 2.2 An image in its file's shape is never wider than the sheet, and one of a `cid:` is drawn
- [x] 2.3 The email's style baseline loses the seven lines this closes, and `BoxStyle.MaxHeight` says why it stays

## 3. The plain text

- [x] 3.1 An address is said once, and what `excludeFromSemantics` marks is not said

## 4. Proof and documentation

- [x] 4.1 Each part undone by itself fails a test, and so does the plausible wrong one: a sheet of 100% capped at 600, a minimum height that
  forgets the padding, an image that shrinks in a row
- [x] 4.2 The wiki's page of the email and its upgrade notes, in every language, `docs/PRIOR-ART.md` and the ledger
