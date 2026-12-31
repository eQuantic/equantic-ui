# Proposal

Closes #2747 and #2863, two Bugs.

## Why

A control that stands beside other content in another control answered a press differently on each target, and on neither as
Flutter does.

- In a browser a click goes up from the control a person pressed to every control around it. A "Pin" button at the end of a
  row that opens a file pinned it and opened it, a link in a card was followed and the card pressed, and a field in a link put
  the caret in the field and left the page. Nothing an app writes could stop it.
- On Photon a button in a row kept its press, but a link or a field drawn in a pressable gave its own to the pressable: a card
  with a link in it opened the card, and the link was never followed.
- On Photon a link or a field in a dialog, a bottom sheet or a drawer gave its press to the scrim behind the layer, which closed
  it (#2863).
- A disabled button in a link kept the press from it on Photon and in a browser, where it leaves the press of a row to the
  row.
- On Photon a press on what stands in a menu's item brought the keyboard there, off the trigger the menu's keys are walked
  from. In a browser it stayed.

## What Changes

- **A press is the innermost control's under it, on both targets**: a pressable, a link, a field, a code or a sheet surface, an
  input shape of a drawing. What is around it does not run, and shows no press.
- **A control that takes no press leaves it to what is around it**, a pressable or a link: one that is disabled, or one with
  nothing to run.
- **What stands in a pressable that may not take the keyboard leaves the keyboard where it is, on Photon too**, but for a
  field, which is typed into. In a browser a field there takes it now as well.
- A pressable whose content is one control goes on being that control: both presses run, the control's first (#2319, #2494,
  #2646).

**Breaking, for an app that counted on it**: a pressable that holds a link or a button beside other content no longer hears
their clicks in a browser. One whose whole content is that link or that button still does. Upgrading says what to write
instead.

## Impact

- `PhotonHost`, `LentControl`, `dom/press-owner.ts`, the reconciler's click listeners, the app's router, `gesture-arena.ts`, `press-keys.ts`,
  the lowering of a `Link` that holds a field, and the pressed look's selector on both sides.
- `openspec/specs/hit-targets`, `openspec/specs/screen-reader-parity`, `openspec/specs/gesture-recognizers`,
  `openspec/specs/interaction-states`
