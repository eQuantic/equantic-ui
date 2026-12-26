# A press is a box on the web

## Why

On the web a `Pressable` placed by a `Positioned` does not stand at the offset it was given (#2763). A 16 by 16 icon at
`bottom: 0` floats 3.5 px over the edge, and a line of text 18 px tall leaves 2 px over it at `top: 0`. Photon puts both at
their offset.

The cell the lowering writes is a block, and a press is a `button`, which is inline to the browser. So the browser lays it on
a line of text: the cell is as tall as that line, and the press stands on the line's baseline. The cell is not alone in it. A
`Box` is a plain block too, and one around a press was up to 4 px taller than what it holds, where Photon's is as tall.

## Prior art

- **Flutter** lays every component out as a box. `Positioned` gives its child constraints and an offset, a button among them,
  and nothing in the tree is on a line of text unless it is put inside a `Text.rich`.
- **.NET MAUI** arranges a `Button` as a view, at the bounds its layout gives it.
- **Blazor** writes the page's own HTML, so a `button` in it is inline until the app's CSS says otherwise.

The vocabulary's `Pressable` is Flutter's: a box around a box. The browser's default is what the realizer has to undo, as it
already undoes the button's padding, border and background.

## What Changes

The rule every press carries (`eq-press`, in the theme's stylesheet) says `display: block`.

- As a block a button keeps the width of what it holds, which HTML asks of a button and both engines do, so a press between two
  anchors or in a box is not stretched, as `layout` already says of it.
- In a flex or a grid parent nothing changes: each makes a block of its item.
- One rule reaches every parent that is a plain block, a press behind a `Focus` or a `Shortcut` included, whose element has no
  box.
- A press that holds one control and nothing else yields the button to it and is a `span` (#2319), which as a block would be
  as wide as its parent. Both lowerings mark it with a class of its own, `eq-press-around`, whose rule makes it an inline
  block at the top of its line, so it hugs the control. The control is found through what draws no box, an `InView` or an
  `AnimatedBuilder` around it, and through another press around it. One whose control is shorter than a line of text still
  leaves the rest of that line under it in a plain block, as it did. One whose control fills its width stays a block, or the
  control would have no width to fill.

## What was not chosen

- **A flex or a grid cell.** Each stretches the press across its line, or stops stretching the box beside it, which
  `layout` asks to span its two anchors. And it leaves the `Box` as it is.
- **`display: table` for the press around a control.** It hugs in a block, and in a column it stops eliding a title: a row
  300 wide measured 540.
- **A selector for the press around a control**, `span:has(> button)`. It misses the control inside an `InView`, whose
  element stands between the two, and a browser without `:has` stretches every one of them.
- **`vertical-align: top`, for every press.** The press leaves the baseline and the line stays: a 16 px icon's cell is still as tall as a line.

## Impact

- `ThemeStylesheet`, one declaration and one rule, and one class in both lowerings. No public name moves.
- A box around a press is up to 4 px shorter than it was, which is what Photon draws.
- In markup an app writes by hand (`HtmlElement`), a press beside text or beside another press stands on a line of its own. A
  `Row` puts them side by side.
