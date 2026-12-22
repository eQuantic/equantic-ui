# Proposal

Closes #2589, a sub-issue of #2498.

## Why

A code line wider than its view was cut on Photon. `CodeBlock` sizes its code to the widest line of the document, and
counted that line's characters and one column more, while the row that draws a line gives it 12 dp of padding on either
side. The widest line was short of room by the padding less that column, about 17 dp. A row that does not fit takes
the difference from its texts (the truncation contract), so each coloured run of the line gave some of it back as an
ellipsis: `priva… readon… Li…`. The view then scrolled, over a line already cut. A browser drew the same tree whole,
because the padded box a line stands in is never narrower than its content there.

## What Changes

- `CodeBlock` sizes its code to the widest line with the padding the line's row gives it, and to a folded header with
  its marker by the same sum. One method answers both, and the row takes its padding from the number that says where
  column zero begins (`CodeMetrics.ContentLeft`).
- An editor, a block and both sides of a diff draw on it, so all of them keep a long line whole.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `code-editor`: a line wider than the view is drawn whole and scrolls to its last character, on the web and on Photon.

## Impact

- **Public surface** and **developer surface**: none.
- **The web**: the code scrolls 24 px further, so its last column stands clear of the view's edge by the padding.
- **Tests**: `CodeLongLineTests` on Photon, with a monospaced measurer and with CoreText on a Mac, and
  `code-long-line.spec.ts` in a browser.
