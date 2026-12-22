## Why

Closes #2060, a Bug. A `MergeSemantics` with a heading level whose subtree says nothing is no stop on Photon, and was
still a heading on the web. Two shapes reach it. An empty title, as the Wallet's Detail screen writes
(`AppBar("", leading: …)`), was an empty `<h1>`: a heading a reader lands on and hears nothing from, which axe reports as
`empty-heading`. A title made only of controls was a `div` with `role="heading"` and no `aria-labelledby`, which a browser
names from its content, so the button's words were the heading's name on the web and there was no heading on Photon.

## What Changes

- The web decides that a merge's host is a heading after it has read the merge's parts, and only when one of them says
  something. Otherwise the host is a plain one around what it draws: no `h1`-`h6`, no `role="heading"`, no `aria-level`.
  It is the rule `SemanticsVisitor` already applies on Photon, and the server and the browser apply it alike.
- A text with a link in it, a group its author named and a part named over a control name the heading. What holds a
  control is not hidden, since that would hide the control, and a named group that holds none is, so it is not heard again.
  Leaving any of them out would take the heading from a title Photon announces.
- What an inner merge already made one control of names no heading around it, as Photon hears the control alone.
- A name of spaces says nothing on either target: Photon leaves it out of a merge, and the web hides a picture named so.
- The host keeps its size and its cap, so nothing draws differently.

Nothing an app writes changes, and the public surface does not move.

## Capabilities

### Modified Capabilities

- `screen-reader-parity`: "A merged subtree can be one heading" says what a merge with nothing to say is.

## Impact

- `src/eQuantic.UI.Web`: `LowerMergeSemantics` and `MergedReading`, which answers the ids that name the host instead of
  writing them on it.
- `src/eQuantic.UI.Native.Components`: the names `SemanticsVisitor` joins for a merge.
- `src/eQuantic.UI.Runtime`: `lowerMergeSemantics` and `mergeReading`, their twins. The served runtime's size record.
- `MergeAsHeadingSemanticsTests`, `SemanticsParityTests` and `navigation-content.spec.ts` hold every shape, and the
  component parity fixture compares what the two producers write for them.
