## ADDED Requirements

### Requirement: A look's transition is laid over the one beneath it by channel

`PartStyle.Merge` and `PartDiff.Merge` SHALL answer `TransitionSpec.Merge(under.Transition, over.Transition)`, and
`PartStyle.ApplyTo` SHALL lay the look's transition over the box's own the same way: the entries of the look beneath
followed by the upper one's, so a channel the upper look names takes its motion and every other channel keeps the one
it had. A look that states `TransitionSpec.Snap()` before its own entries SHALL leave nothing of the transition
beneath it.

#### Scenario: A theme that states the colours over a base that states the corners

- **WHEN** `new PartStyle { Transition = TransitionSpec.Colors(15) }` is merged over a look whose transition is
  `TransitionSpec.Of(StyleChannels.Corners, Motion.State)`
- **THEN** the part's colours glide in 15 ms and its corners on `Motion.State`

#### Scenario: A theme that re-times everything

- **WHEN** `new PartStyle { Transition = TransitionSpec.All(300) }` is merged over that same look
- **THEN** the part's corners glide in 300 ms

#### Scenario: A look laid over a box that glides

- **WHEN** a look whose transition is `TransitionSpec.Colors(15)` is applied to a box whose own is
  `TransitionSpec.Of(StyleChannels.Colors | StyleChannels.Shadow, Motion.Press)`
- **THEN** the box's colours glide in 15 ms and its shadows on `Motion.Press`

#### Scenario: A look that replaces the motion beneath it

- **WHEN** a look states `TransitionSpec.Snap().And(TransitionSpec.Colors(15))` over that box
- **THEN** the box's colours glide in 15 ms and its shadows change at once

### Requirement: A part's diff states the motion into its state

A `PartDiff` SHALL state a `Transition`, merged by `PartDiff.Merge` as a look's is and handed to the `StyleDiff` it
resolves to, for a hover, a focus, a press and the populated state. The transition of `PartStyle.Disabled` SHALL be
laid over the look's own when the part is disabled. The member SHALL be held to `StyleDiff.Transition` by the mirror
test, and SHALL reach the browser in the theme's JSON with a transition's further entries.

#### Scenario: A theme sets the motion into a focus for a subtree

- **WHEN** a theme laid over a subtree states `Focus = new PartDiff { Transition = TransitionSpec.Colors(45) }` for a
  part whose look states `TransitionSpec.Colors(15)`
- **THEN** every such part under it glides its colours in 45 ms into a focus and in 15 ms out of it, on the web and
  on Photon, and a part outside the subtree in 15 ms both ways

#### Scenario: A part that becomes disabled at once

- **WHEN** a look states `Disabled = new PartDiff { Opacity = 0.38f, Transition = TransitionSpec.Snap() }` and its
  component is built disabled
- **THEN** the next frame draws the part at 0.38

#### Scenario: A style member the part diff has not heard of

- **WHEN** `StyleDiff.Transition` exists and `PartDiff` states no `Transition` and no line for it
- **THEN** the mirror test fails naming the member

#### Scenario: A state's motion crosses to the browser

- **WHEN** a theme whose button look states a focus transition of two entries is served
- **THEN** the page's theme holds both entries, and a part the browser builds glides as the server's does

### Requirement: Material's buttons state their state layer's and their elevation's motions

Under `MaterialTheme` a button's look SHALL state Compose's own values wherever a duration and a curve say them: its
colours at 15 ms on a linear curve, and at 45 ms on a linear curve into a focus; its shadows at 120 ms on the curve
(0.4, 0, 0.2, 1) into a hover, and at 120 ms on (0.4, 0, 0.6, 1) at rest; each on an entry of its own, apart from the
entry its corners glide on. Each value SHALL carry, in a comment beside it, the file and the constant it was read
from.

#### Scenario: A state layer half way into a focus

- **WHEN** a filled `Button` under `MaterialTheme` has been focused for 22.5 ms
- **THEN** both targets draw its container half way to its focused fill

#### Scenario: A state layer leaving a focus

- **WHEN** the focus leaves that button, its glide ended, and 7.5 ms pass
- **THEN** both targets draw its container half way back

#### Scenario: A button raised under the pointer

- **WHEN** an elevated `Button` under `MaterialTheme` has been hovered for 60 ms
- **THEN** both targets draw its shadows at the value of the curve (0.4, 0, 0.2, 1) at one half between the levels 1
  and 2, and its state layer's fill where it ends

#### Scenario: The shape apart from the colours

- **WHEN** a button under `MaterialTheme` has been pressed for 15 ms
- **THEN** its pressed fill is where it ends and its corners are still on their way
