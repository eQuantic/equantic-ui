- **2026-12-21 · On Photon a pressable around a control runs as that control**: two Bugs under #2498
  ([#2494](https://github.com/eQuantic/equantic-ui/issues/2494),
  [#2492](https://github.com/eQuantic/equantic-ui/issues/2492)). A `Menu` around an `IconButton` with a press of its own
  is one control since #2487: one stop, the button's role, the menu's name and state. On Photon the pair still ran as
  two. Enter on the focused stop ran the menu's press alone, and the icon button's never ran; a tap landed on the icon
  button and ran its press alone, and the menu never opened. On the web the button's click does both, as it bubbles.
  The rule for which control a pressable lends itself to is now one class, `LentControl`, read by the semantics walk
  and by the emit walk, which keeps the control on the wrapper's hit region. The host runs every press of the control,
  from it out, wherever one is asked for: a key, a reader's activation, a tap and a pointer's release. Two such
  pressables around one button all run, and are named by the outer one, as on the web, where Photon kept the inner
  one's name and id. The Tab stops, which #2494 first named, were measured to be one already. Proposed and archived
  through OpenSpec (`openspec/specs/screen-reader-parity`).
