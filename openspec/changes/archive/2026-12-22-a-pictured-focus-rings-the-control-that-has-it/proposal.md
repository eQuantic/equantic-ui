# Proposal

Closes #2493, a Bug under #2498.

## Why

A pressable whose content is one control lends itself to it (#2319): the wrapper is no stop of the keyboard's, and a real
focus lands on the control. A pictured focus, `Simulated(SimulatedState.Focused, …)`, still marked the wrapper, so a gallery
drew the ring around the wrapper's box, square and outside the button, where the keyboard never puts it.

## Prior art

- **Flutter** pictures nothing: a golden test focuses the `FocusNode` itself, so what it draws is where a focus lands.
- **Blazor** and **.NET MAUI** have no picture of a state. A browser's own tools force `:focus-visible` on one element, which
  the person picks.

A picture here is asked of a subtree, so the lowering has to say which control in it a focus reaches, and it already does.

## What Changes

- **A pictured focus of a pressable that lent itself to its control marks that control**, in both web lowerings. Every other
  pressable is marked as it was, one that holds a control among other things included.

Photon already rings the box of the pair, pictured and real alike, and does not change.

## Capabilities

### Modified Capabilities

- `interaction-states`: which control a pictured focus rings. The scenario of a picture of a row around a control now says that
  the row holds something beside it.
