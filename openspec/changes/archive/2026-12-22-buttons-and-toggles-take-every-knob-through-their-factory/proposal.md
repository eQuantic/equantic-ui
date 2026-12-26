# Proposal

Closes #2143, a slice of #2122.

## Why

A button, an icon button, a checkbox, a chip, a segmented control, a pressable and a link could only be given part of
their knobs through an object initializer. A screen wrote `new Button("Save") { Disabled = !valid }` or
`new Link("/docs", title) { KeepsPosition = true }`, against the rule that trees are written with factories, because the
factories took none of those knobs, and `Button` is the first component most screens write. `factory-knobs.baseline.txt`
listed 15 of them in this family. The factories reached twelve more only through a tail that set them after `new`: six
of `Pressable`, three of `Link`, two of `Checkbox` and one of `SegmentedControl`, which kept the initializer as a second
door to the same knob (#2349). A factory parameter added after the prerelease label goes would be a removal that
`EqStableVersionRemovesNoContractMember` refuses until 2.0, so the family takes its final shape before 1.0.

## What Changes

- **Each knob is an optional constructor parameter, after the ones the constructor had, and the factory mirrors it**,
  the shape Edgar settled for every slice of #2122 on 2026-12-09: `Button`'s `disabled`, `expand` and
  `loading`, `IconButton`'s `disabled` and `selected`, `Checkbox`'s `disabled`, `label`, `error` and `indeterminate`,
  `Chip`'s `variant`, `SegmentedControl`'s `stretch`, `size` and `disabled`, `Pressable`'s `label`, `selected`,
  `disabled`, `expanded`, `role`, `canRequestFocus`, `mixed` and `treePlace`, and `Link`'s `label`,
  `current`, `opensBeside` and `keepsPosition`. Each property loses its `init`, and nothing is kept beside the new
  shape. A positional call of a constructor compiles unchanged.
- **The factory tails go**: what they set after `new` is the constructor's now, in the order the factory had, and each
  factory hands every knob on by position. `Pressable.OnPressed` and `Link.Destination`, already constructor
  parameters, lose their `init` too, so neither node keeps a second door.
- **Every call site moves off the initializer**: the components that draw through a pressable, the charts, both
  realizers' scrims, the samples, the templates, the benchmark app and the tests pass the knobs by name.
- **The vocabulary's `Pressable` and `Link` take them positionally, in the C# order.** Their config object keeps only
  the node's own settings. The transpiled twins are written again.
- **The other 13 lines leave `factory-knobs.baseline.txt`**, which the regenerator only shrinks. #1899 took the two of
  the initial focus, which `Focus(autofocus: true)` says now.

Nothing draws or reads differently: the component parity fixture and the variant matrix stay as they were. A look or a
size a control does not have yet is not in this change (#2570, #2572).

## Impact

- `eQuantic.UI.Primitives`: `Pressable`'s and `Link`'s constructors and properties (a contract break, in preview).
- `eQuantic.UI.Components`: `Button`, `IconButton`, `Checkbox`, `Chip` and `SegmentedControl`, their factories and the
  `Pressable` and `Link` factories.
- `eQuantic.UI.Runtime`: the vocabulary's `Pressable` and `Link`, the regenerated twins and the specs that build them.
- `eQuantic.UI.Design`: the inspector describes an argument its method says nothing of with the words of the property
  it sets, so a moved knob keeps its description.
- `eQuantic.UI.Templates`: the two shells whose links say which page the reader is on.
- `tests/eQuantic.UI.Web.Tests/Coverage/factory-knobs.baseline.txt`.
- The wiki's Upgrading page and the guide pages that set one of these through an initializer.
  `openspec/specs/component-factories`.
