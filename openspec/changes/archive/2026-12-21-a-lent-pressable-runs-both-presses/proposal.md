# Proposal

Closes #2494 and #2492, Bugs under #2498.

## Why

The issue as filed said a pressable around a button with its own press was two Tab stops on Photon. Measured on main, it
is one: the pressable emits its content with its focus stops suppressed, and the stop is the node the semantics name.
What the pair does not do on Photon is run as one control. A key on the focused stop ran the wrapper's press alone, so
the icon button's own press never ran. A tap landed on the icon button, drawn over the wrapper, and ran its press alone,
so the menu never opened. On the web the button's click runs its own handler and bubbles to the wrapper's, and does both.

#2492 is the same rule one level deeper. With two such pressables around one button, the semantics walk kept what the
inner one lent, the last it met, so the stop was named by the inner pressable and carried its id, while the focus and the
press were the outer one's. The web writes the outer one's name over the inner's.

## What Changes

- **One rule for which control a pressable lends itself to**, `LentControl`, read by the semantics walk and by the emit
  walk, which records the lent control on the wrapper's hit region.
- **The host runs a press as the web's click bubbles.** A key on the focused stop and a reader's activation click the
  control, so its press runs and then the wrapper's. A tap and a pointer's release run what they land on and go out: both
  presses on the control, and the wrapper's alone on what it shows around the control, a card's padding. Pressables nested
  around one control all run, from there out, and a wrapper is found by where the control stands, not by its object.
- **The pair holds the keyboard at its one stop.** A click on the control leaves the focus on the wrapper's stop, the node
  the semantics name, where it used to stay on the control, which is no stop: Tab then began at the first one again. And a
  wrapper with no press of its own around a control that has one is a stop, where the pair had none.
- **The outermost pressable's label, state and id stand** in the semantics walk, an inner one filling what is unsaid.

## Capabilities

### Modified Capabilities

- `screen-reader-parity`: a pressable around one control runs as that control, its press and the wrapper's, on Photon.
