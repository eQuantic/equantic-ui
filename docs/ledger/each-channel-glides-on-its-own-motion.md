- **2026-12-26 · Each channel glides on its own motion, and into each look**: a box stated one motion for everything
  that glides in it, whichever way it went, and no design language does. Compose fades a state layer in 15 ms and in 45
  into a focus, raises a button on one curve and lowers it on another, and Fluent 2 grows a focus line in 200 ms and
  takes it away in 50. A `TransitionSpec` holds further entries, written `first.And(next)`, the later one winning where
  two name a channel, and `StyleDiff.Transition` and `PartDiff.Transition` state the motion INTO a state: a change glides
  on the motion of the look it arrives at. Looks merge their motions channel by channel, where a part's transition
  replaced the whole one beneath it. On the web a state's motion is a custom property the resting list reads, measured
  in Chromium and Firefox before the design settled on it, and on Photon every channel keeps a clock of its own, so a
  glide turned round half way takes the part of its time it has gone, as a browser's does. `MaterialTheme`'s buttons
  state Compose's 15, 45 and 120 ms, read from `Ripple.kt` and `Elevation.kt`. Proposed through OpenSpec
  (`each-channel-glides-on-its-own-motion-into-each-look`), under
  [#2728](https://github.com/eQuantic/equantic-ui/issues/2728) and
  [#3012](https://github.com/eQuantic/equantic-ui/issues/3012).
