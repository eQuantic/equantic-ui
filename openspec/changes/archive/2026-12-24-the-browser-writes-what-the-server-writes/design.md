# Design

## Prior art

Flutter and .NET MAUI lower a tree once, and Blazor renders a prerendered component again when it becomes interactive, so none of the
three holds two lowerings to one markup. Here the browser adopts the server's elements, so the two lowerings are one contract, held
by `component-parity.fixture.json`: C# writes the tree, and the TypeScript lowering must answer the same.

## Which side moves

Each case takes the side that was right, never a compromise between the two:

- **A field in a pressable: the server's.** Its lowering already yielded the button and said why.
- **An empty text: the server's.** Markup cannot hold an empty text node: a parser makes none, so a tree with one differs from
  every page the server sends.
- **An empty label: the browser's**, which is Photon's as well. `aria-label=""` names nothing, and ARIA reads an icon with it as an
  image nobody described.
- **`aria-pressed` on another role: neither's.** It is a button's state (`aria-pressed` is supported on `button` alone), so a
  control that says it is a checkbox, a switch or a radio keeps `aria-checked`, and a link has no such state.

## One place for each

`textLeaves` in the browser answers what an element holds when it says a text: the words, or nothing. Every lowering that wrote a
text node goes through it, so the check is not repeated at each. `FOCUSABLE_TAGS` was the browser's list of controls and is the
one asked. `Name` on the server answers what a label names.

## What this leaves

A click on the field still presses the row, as it does on Photon: the field is in the pressable. An app that wants the field alone to
hear it puts the field beside the pressable.
