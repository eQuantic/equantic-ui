- **2026-12-21 · On Photon a pressable around a control runs as that control**: two Bugs under #2498
  ([#2494](https://github.com/eQuantic/equantic-ui/issues/2494),
  [#2492](https://github.com/eQuantic/equantic-ui/issues/2492)). A `Menu` around an `IconButton` with a press of its
  own is one control since #2487: one stop, the button's role, the menu's name and state. On Photon the pair still ran
  as two. Enter on the focused stop ran the menu's press alone, and the icon button's never ran; a tap landed on the
  icon button and ran its press alone, and the menu never opened. On the web the button's click does both, as it
  bubbles. The rule for which control a pressable lends itself to is now one class, `LentControl`, read by the
  semantics walk and by the emit walk, which keeps the control on the wrapper's hit region. The host runs a press as
  the web's click bubbles: a key and a reader's activation run the control's press and go on out, and a pointer starts
  from what it lands on, so a card's padding around its one control runs the card's press alone. The pair holds the
  keyboard at its one stop: a click on the control left the focus on it, which is no stop, so Tab began at the page's
  first one again, and a pressable with no press of its own around a button that has one was no stop at all. A pair
  whose control may not take the keyboard is no stop. Two such pressables around one button all run, and are named by
  the outer one, as on the web, where Photon kept the inner one's name and id. The Tab stops, which #2494 first named,
  were measured to be one already. Proposed and archived through OpenSpec (`openspec/specs/screen-reader-parity`).
