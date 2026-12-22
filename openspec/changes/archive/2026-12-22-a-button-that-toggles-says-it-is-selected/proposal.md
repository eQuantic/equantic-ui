# Proposal

Closes #2624, a bug under #2498.

## Why

A button that toggles states it with `Pressable.Selected`: a filter chip, a toggled icon button, an app's own
`Pressable`. The web writes `aria-pressed` for it, and nothing else in the SDK heard it.

- **The test harness.** `ComponentTester`'s `Announcement` reads `aria-selected`, `aria-expanded` and `aria-checked`,
  and never `aria-pressed`, so a test finds a toggled button and cannot tell whether it is on.
- **Photon.** `Pressable.Selected`'s own documentation says native reports it as the node's selected state. The
  semantics walk reported it for a tab, an option, a grid cell and a tree item, and for a button it answered null: a
  chip that is on was a plain button to VoiceOver, TalkBack and Narrator, its state a fill.
- **The Photon harness.** `PhotonTester` finds a node by the name it announces and hands back its measurement, so no
  test could ask what Photon announces of it, this state or any other.

## What Changes

- `Announcement.Selected` is also a button's, read from `aria-pressed`: true when it is on, false when it is off, and
  null when it toggles nothing. The word is the vocabulary's, `Selected`, on both targets, and no ARIA name reaches a
  test.
- Photon's semantics walk reports a button's `Selected`, and a pressable that lends itself to the button it holds
  lends that state with its name, as the web writes `aria-pressed` on the held button.
- The Windows bridge offers a button that toggles as UI Automation's Toggle, as Core-AAM maps `aria-pressed`. The
  other bridges already say a node's `Selected` for any role.
- `PhotonTester.Semantics` lists what Photon announces in the last frame, as `ComponentTester.Semantics` does for the
  web.

## Capabilities

### Modified Capabilities

- `component-testing`: an announcement says whether a button that toggles is on, and a test reads what Photon
  announces.
- `native-accessibility`: a button's selection reaches the native tree, and UI Automation as a toggle.

## Impact

- `eQuantic.UI.Testing` keeps its surface: `Announcement.Selected` existed, and is no longer always null on a button.
- `eQuantic.UI.Native.Testing` gains `PhotonTester.Semantics`.
- A Photon app whose buttons state `Selected` is heard differently: each platform says the state after the name.
