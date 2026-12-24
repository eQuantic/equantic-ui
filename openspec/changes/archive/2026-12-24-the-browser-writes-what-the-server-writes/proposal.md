# The browser writes what the server writes

## Why

A page is lowered twice, by the server in C# and by the browser in TypeScript, and hydration adopts the server's markup only where
the two agree. Five small cases did not, and two more wrote the same wrong attribute on both sides:

- A `Pressable` around a field is a `span` from the server and was a `button` once the browser drew it (#2819). HTML lets no field
  stand in a `button`, and Chromium presses the button at every space typed in one: a row with a city to type in it ran its own
  press twice while a person typed "Rio de Janeiro".
- A `Pressable` that lends itself to the control it holds wrote `aria-pressed` on it whatever that control was (#2803), on both
  sides. A checkbox and a switch say what they are in `aria-checked`, and ARIA gives them no `aria-pressed`.
- A text with no words is an element with nothing in it from the server, and held an empty text node in the browser (#2100), so
  the two trees differed by a node. A field with no helper line is one, in every form.
- A `Pressable` around a group, a live region, a named region or a set of radios that held a control lent itself to that control on
  the server, which read none of what those write, and was a button of its own in the browser and on Photon.
- A `Text` handed a list of runs with none in it lost its words on the server.
- `aria-expanded` was written on a radio and an option, on both sides, and ARIA gives it to neither.
- A label with no words was an empty `aria-label` from the server and nothing in the browser, and an icon or a drawing with one was
  an image with no name to a reader, where the browser and Photon say that it is decoration.

The parity fixture recorded the empty text as a known divergence.

A pressable that yields its `button` to a control it holds had a second cost. The browser presses a `button` at Enter and Space and
no `span`, so a row with a link in it, or a card with a "Pin" button, took the keyboard, said that it was a button, and answered
neither key (#2844). A pressable around a field joins them here.

## What changes

- The browser counts as a control every element the server counts: a `button`, a link, an `input`, a `select`, a `textarea` and
  what states the role `button`.
- `aria-pressed` is written on a control whose role is a button's, on both sides.
- `aria-expanded` is written on no radio and no option, on both sides.
- The browser writes no text node for a text with no words, and takes the server's words out of an element it draws with none.
- The server writes no name for a label with no words, and neither side names a camera's preview nobody named.
- A pressable is lent to a control only through boxes that say nothing of their own, on the server as in the browser.
- A text with an empty list of runs shows its words on the server.
- Enter and Space press a pressable that yielded its `button`, in the browser, as they press a `button`.
- The parity fixture holds a case of each, and its list of known divergences is gone.

## Impact

- `web-lowering`: two requirements added. `hydration-contract`: one modified.
- `src/eQuantic.UI.Runtime/src/shared/lowering`, `src/eQuantic.UI.Web`. The two keys are `src/eQuantic.UI.Runtime/src/dom/press-keys.ts`, which a
  drawing's input shapes use as well, in place of a handler of their own. No public API changes, and an app writes nothing new.
