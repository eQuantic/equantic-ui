- **2026-12-21 · On Photon a pressable around a control runs as that control**: a Bug under #2498
  ([#2494](https://github.com/eQuantic/equantic-ui/issues/2494)). A `Menu` around an `IconButton` with a press of its
  own is one control since #2487: one stop, the button's role, the menu's name and state. On Photon the pair still ran
  as two. Enter on the focused stop ran the menu's press alone, and the icon button's never ran; a tap landed on the
  icon button and ran its press alone, and the menu never opened. On the web the button's click does both, as it
  bubbles. The rule for which control a pressable lends itself to is now one class, `LentControl`, read by the semantics
  walk and by the emit walk, which records the control on the wrapper's hit region. The host runs the control's press
  and then the wrapper's wherever the pair's press is asked for: a key, a reader's activation, a tap and a pointer's
  release. `APressableThatLentItselfIsOneStopTests` drives both on Photon, failing on main, and counts one stop on each
  target. The stops, which the issue first named, were measured to be one already. Proposed and archived through
  OpenSpec (`openspec/specs/screen-reader-parity`).
