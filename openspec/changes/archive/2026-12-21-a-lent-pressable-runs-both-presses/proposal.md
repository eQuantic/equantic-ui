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
- **The host runs a lent pair's presses together**, the control's and then the wrapper's, at every site that runs a
  press: a key on the focused stop, a reader's activation, a tap, and a pointer's release. Pressables nested around one
  control all run, from the control out, and a wrapper is found by where the control stands, not by its object.
- **The outermost pressable's label, state and id stand** in the semantics walk, an inner one filling what is unsaid.

## Capabilities

### Modified Capabilities

- `screen-reader-parity`: a pressable around one control runs as that control, its press and the wrapper's, on Photon.
