# Interaction states

## MODIFIED Requirements

### Requirement: A disabled control shows none of its states

No box inside a disabled `Control` or a disabled `Pressable` SHALL apply a `Hover`, a `Focus` or a `Pressed` diff,
real or pictured, up to an enabled control nested in it, on the web and on Photon.

#### Scenario: A disabled field

- **WHEN** a `Control` with `disabled: true` holds a box with a `Hover` border and the pointer is over it, or the
  control is drawn inside `Simulated(SimulatedState.Hovered | SimulatedState.Focused, …)`
- **THEN** neither target draws the border, and the web writes the box no state rule

#### Scenario: A state pictured inside a disabled control

- **WHEN** a disabled `Control` or `Pressable` holds a `Simulated(SimulatedState.Hovered, …)` around a box with a `Hover`
  fill, at rest, in a scrolled header with a `Scrolled` fill, or in a collapsing one with a `Collapsed` fill
- **THEN** neither target draws the hover's fill: the box is drawn at rest, in its scrolled look and in its collapsed one
