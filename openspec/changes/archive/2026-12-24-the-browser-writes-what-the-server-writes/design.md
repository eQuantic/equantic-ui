# Design

## Prior art

Flutter and .NET MAUI lower a tree once, and Blazor renders a prerendered component again when it becomes interactive, so none of the
three holds two lowerings to one markup. Here the browser adopts the server's elements, so the two lowerings are one contract, held
by `component-parity.fixture.json`: C# writes the tree, and the TypeScript lowering must answer the same.

## Which side moves

Each case takes the side that was right, never a compromise between the two:

- **A field in a pressable: the server's.** Its lowering already yielded the button and said why.
- **An empty text: the server's.** Markup cannot hold an empty text node: a parser makes none, so a tree with one differs from
  every page the server sends. Hydration kept what the server had written past the client's children, and the empty node was what
  the next words were written over. With no node there, a line the server wrote as "Last saved 10:42" and the client drew empty
  would show "SavedLast saved 10:42" at its next words, so hydration takes a text of that kind out of the document. An element the
  client does not draw stays, as it did.
- **A control behind a host that speaks: the browser's**, which is Photon's as well: `Group`, `LiveRegion`, `Semantics` and an
  `Adjustable` say a role or a name around what they hold.
- **An empty list of runs: the browser's**, which is what `PlainContent`, an email and Photon read.
- **An empty label: the browser's**, which is Photon's as well. `aria-label=""` names nothing, and ARIA reads an icon with it as an
  image nobody described.
- **`aria-pressed` on another role: neither's.** It is a button's state (`aria-pressed` is supported on `button` alone), so a
  control that says it is a checkbox, a switch or a radio keeps `aria-checked`, and a link has no such state.
- **`aria-expanded` on a radio or an option: neither's.** ARIA 1.2 lists it for neither role.

## The keys of a pressable that yielded

The three write a control once, so none meets this. In Flutter a button is an `InkWell`, which binds `ActivateIntent`, and
`WidgetsApp.defaultShortcuts` turns Enter and Space into it, whatever the control holds. Blazor and MAUI leave the keys to the
element the platform draws. Here the element is a `span`, so the runtime does what the browser does for a `button`, measured in
Chromium and in Firefox: Enter presses on the way down and at each repeat, Space on the way up, where it went down, and scrolls
nothing.

- **One listener on the window, in the bubble phase,** and not a handler for each control. A browser presses a `button` after every
  listener has heard the key, and only if none took it. So a list that runs its highlighted row at Enter, or an item the keyboard is
  carrying, keeps the key, and no composite has to know of the control inside it. A script of the page's that stops the key's
  propagation keeps it too, which a `button` would still answer: the browser asks it after every listener, whoever stopped it.
- **It answers a key whose target is the control itself.** A space typed in the field inside it, or Enter on the link inside it, has
  another target.
- **It presses by a click,** as a browser does, so a pressable that lent itself to the control hears it.
- **A drawing's input shape goes through it too.** It had a handler of its own, which pressed at Space on the way down. Its click does
  not bubble: nothing lends itself to a shape, and no pressable around it hears its keys. A link around it is followed, as it is
  by a pointer on the shape: #2747 decides both.
- **A chord with Enter is left alone,** as Chromium leaves it on a `button`. Firefox presses.

## One place for each

`textLeaves` in the browser answers what an element holds when it says a text: the words, or nothing. Every lowering that wrote a
text node goes through it, so the check is not repeated at each. `FOCUSABLE_TAGS` was the browser's list of controls and is the
one asked. `Name` on the server answers what a label names.

## What this leaves

A script that filled an element the app draws empty before the runtime loaded reads as the server's words, and they leave the
document. Only a custom element's and an editable one's can be told from those. A script's belong in an element the app does not draw,
or in a custom one.

A click on the field still presses the row: what a press on a control inside another one runs is #2747, on both targets. On Photon
such a press does not reach the field either, so the caret goes there by the keyboard alone.
