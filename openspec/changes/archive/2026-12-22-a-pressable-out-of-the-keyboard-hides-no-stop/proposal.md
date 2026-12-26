# Proposal

Closes #2646, a Bug under #2498, found by the review of #2632.

## Why

A `Pressable` that may not take the keyboard (`CanRequestFocus = false`) around a button that may was two controls on the
web and one on Photon, and the two answered differently:

- Tab reached the button on the web, and nothing on Photon: the wrapper hid every stop inside it and was none itself.
- A press on the button ran both presses on the web, and the button's alone on Photon.
- That press left the keyboard where it was on the web, since the wrapper cancelled every press inside it, and moved it on
  Photon to the button, which was no stop.
- On the web the wrapper was a `span` with `role="button"` around a `<button>`, two controls nested, which axe calls
  `nested-interactive`.

A key on a pressable around such a pair ran the two wrappers' presses on Photon and not the button's.

## What Changes

- A pressable that may not take the keyboard lends itself to the one control it holds, as any other does (#2319, #2494): the
  pair is one button, named by the wrapper when it has words, one Tab stop, and every press runs from the button out.
- The control answers for the keyboard. A press on it brings the keyboard to the pair, and a press on what the wrapper shows
  around it leaves the keyboard where it is, which is what the wrapper asked for.

Flutter keeps the same line: `FocusNode.canRequestFocus` says nothing of a node's descendants, and hiding those is a flag of
its own, `descendantsAreFocusable`.

For a developer: nothing to write.

## Parts reached

- Photon: `LentControl`, `HitRegion` and `InputSink`.
- The web: `lowerPressable` in `lowering/interaction.ts` and its C# twin, and the rule of a press that moves no keyboard,
  which an open panel already had, in `lowering/focusables.ts`.
