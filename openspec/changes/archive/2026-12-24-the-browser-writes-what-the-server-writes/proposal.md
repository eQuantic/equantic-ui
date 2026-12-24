# The browser writes what the server writes

## Why

A page is lowered twice, by the server in C# and by the browser in TypeScript, and hydration adopts the server's markup only where
the two agree. Four small cases did not:

- A `Pressable` around a field is a `span` from the server and was a `button` once the browser drew it (#2819). HTML lets no field
  stand in a `button`, and Chromium presses the button at every space typed in one: a row with a city to type in it ran its own
  press twice while a person typed "Rio de Janeiro".
- A `Pressable` that lends itself to the control it holds wrote `aria-pressed` on it whatever that control was (#2803), on both
  sides. A checkbox and a switch say what they are in `aria-checked`, and ARIA gives them no `aria-pressed`.
- A text with no words is an element with nothing in it from the server, and held an empty text node in the browser (#2100), so
  the two trees differed by a node. A field with no helper line is one, in every form.
- A label with no words was an empty `aria-label` from the server and nothing in the browser, and an icon or a drawing with one was
  an image with no name to a reader, where the browser and Photon say that it is decoration.

The parity fixture recorded the third as a known divergence.

## What changes

- The browser counts as a control every element the server counts: a `button`, a link, an `input`, a `select`, a `textarea` and
  what states the role `button`.
- `aria-pressed` is written on a control whose role is a button's, on both sides.
- The browser writes no text node for a text with no words.
- The server writes no name for a label with no words.
- The parity fixture holds a case of each, and its list of known divergences is gone.

## Impact

- `web-lowering`: one requirement added.
- `src/eQuantic.UI.Runtime/src/shared/lowering`, `src/eQuantic.UI.Web`. No public API changes, and an app writes nothing new.
