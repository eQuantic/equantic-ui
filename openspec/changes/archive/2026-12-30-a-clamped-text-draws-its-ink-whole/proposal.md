# A text of a stated number of lines draws their ink whole

## Why

On the web a `Text` that says `maxLines` cuts the tails of its last line and the accents of its first where its style's line is
tighter than the font, though it fits the lines it may take (#3139). The box is as tall as its lines, a tight line leaves the
font's own ink outside it, and the element clips whatever passes it, cut or not. Photon draws the lines it keeps whole, with room
for their ink, so the same heading is two pictures.

## What Changes

- A text of one line is cut at its width alone. Nothing lies under a single line, so nothing is cut above or below it.
- A text of several lines at most is cut past its box, as far as its style's line lets it be with no ink of the line after the
  last one showing. The distance is written beside the role's line height, in the theme's stylesheet, and on the element where a
  text states a style of its own.
- What the two cuts declare is a class of the theme's stylesheet each, `eq-ellipsis` and `eq-clamp`, where every text carried
  them as atomic classes.

## Impact

- Spec: `text-measurement`, one requirement.
- Code: `WebLoweringVisitor.Text.cs` and `lowering/text.ts`, `TypeCss` and `type-css.ts`, `ThemeStylesheet`, and
  `HtmlStyle.OverflowClipMargin`, a new property of the DOM's style.
- An app writes nothing. In Safari, which has no `overflow-clip-margin`, a text of several lines is cut where it was.
