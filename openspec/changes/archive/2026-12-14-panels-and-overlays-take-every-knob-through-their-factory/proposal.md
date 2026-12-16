# Proposal

Closes #2140 and #2141, slices of #2122.

## Why

An anchored panel, an overlay and a banner could only be configured through an object initializer. A screen that
opened a menu under its trigger wrote `new Anchored(anchor, panel) { Open = isOpen, OnDismiss = Close }`, and one that
showed a non-modal layer wrote `new Overlay(sheet) { Modal = false }`. That goes against the rule that trees are written
with factories, because the factories took none of those knobs. `factory-knobs.baseline.txt` listed 24 of them in this
family: `Anchored`'s twelve, `Overlay`'s five, `Popover.Placement`, `Tooltip.Placement`, `Banner`'s three and `Drawer`'s
two. A factory parameter added after the prerelease label goes would be a removal that
`EqStableVersionRemovesNoContractMember` refuses until 2.0, so the family takes its final shape before 1.0.

## What Changes

- **Each knob is an optional constructor parameter, after the ones the constructor had, and the factory mirrors it**,
  the shape Edgar settled for every slice of #2122 on 2026-12-09, which #2074 gave `Shortcut`. Each property loses its
  `init`, and no member is kept beside the new shape. A positional call compiles unchanged.
- **Every call site moves off the initializer**: the components, the samples, the tests and the runtime's specs pass
  the knobs by name.
- **The vocabulary's `Anchored` and `Overlay` take them as constructor arguments** in the C# order, so a transpiled call
  reaches them positionally, and the transpiled twins are written again.
- **The 24 knobs leave `factory-knobs.baseline.txt`**, which the regenerator only shrinks.

Nothing draws or reads differently: the component parity fixture and the variant matrix stay as they were.

## Impact

- `eQuantic.UI.Primitives`: `Anchored`'s and `Overlay`'s constructors and properties (a contract break, in preview).
- `eQuantic.UI.Components`: `Popover`, `Tooltip`, `Banner` and `Drawer`, their factories and the `Anchored` and `Overlay`
  factories, and every component that sets one of these knobs.
- `eQuantic.UI.Runtime`: the vocabulary's `Anchored` and `Overlay`, the regenerated twins and the specs that build them.
- `tests/eQuantic.UI.Web.Tests/Coverage/factory-knobs.baseline.txt`.
- The wiki's Upgrading page, in English and Portuguese. `openspec/specs/component-factories`.
