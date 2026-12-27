# Proposal

Closes #2144 and #2149, two slices of #2122.

## Why

A draggable, an adjustable, a stepper, a calendar and the pickers could only be given part of their knobs through an
object initializer. A screen wrote `new Draggable(sheet) { Axis = DragAxis.Horizontal, Min = -96 }`,
`new Stepper(count) { Min = 1, Max = 9 }` or `new DatePicker(day) { Disabled = true }`, against the rule that trees
are written with factories, because the factories took none of those knobs. `factory-knobs.baseline.txt` listed 20 of
them in this family. The `Adjustable` factory reached four more, and the `DatePicker`, `DateTimePicker` and `Select`
factories their `titleHidden`, only through a tail that set them after `new`, which kept the initializer as a second
door to the same knob (#2349). A factory parameter added after the prerelease label
goes would be a removal that `EqStableVersionRemovesNoContractMember` refuses until 2.0, so the family takes its final
shape before 1.0.

## What Changes

- **Each knob is an optional constructor parameter, after the ones the constructor had, and the factory mirrors it**,
  the shape Edgar settled for every slice of #2122 on 2026-12-09: `Draggable`'s `axis`, `min`, `max`, `restOffset`,
  `onMoved`, `normalized` and `follows`, `Adjustable`'s `value`, `role`, `valueText`, `axis` and `label`, `Stepper`'s
  `min`, `max`, `step`, `size`, `disabled`, `suffix` and `label`, `Calendar`'s `label`, and the `disabled` of
  `DatePicker`, `DateTimePicker`, `TimePicker` and `Select`. Each property loses its `init`, and nothing is kept
  beside the new shape. A positional call compiles unchanged.
- **The factory tails go**: the `Adjustable`'s value, role, words and axis are constructor parameters like its label,
  and the `titleHidden` of `DatePicker`, `DateTimePicker` and `Select` is a constructor parameter before `disabled`.
  Each factory hands every knob on by position. `Draggable.OnReleased` and `Adjustable.OnAdjust`, already constructor
  parameters, lose their `init` too, so no knob of the family keeps a second door.
- **Every call site moves off the initializer**: the components that draw through a draggable or an adjustable
  (`Slider`, `Switch`, `Tabs`, `RadioGroup`, `SegmentedControl`, `SwipeableRow`, `PullToRefresh`, `DataTable` and the
  spreadsheet), the samples and the tests pass the knobs by name.
- **The vocabulary's `Draggable` and `Adjustable` take them positionally, in the C# order.** Their config object keeps
  only the node's own settings. The transpiled twins are written again.
- **The 20 lines leave `factory-knobs.baseline.txt`**, which the regenerator only shrinks.

Nothing draws or reads differently: the component parity fixture and the variant matrix stay as they were.

## Impact

- `eQuantic.UI.Primitives`: `Draggable`'s and `Adjustable`'s constructors and properties (a contract break, in
  preview).
- `eQuantic.UI.Components`: `Stepper`, `Calendar`, `DatePicker`, `DateTimePicker`, `TimePicker` and `Select`, their
  factories and the `Draggable` and `Adjustable` factories.
- `eQuantic.UI.Runtime`: the vocabulary's `Draggable` and `Adjustable`, the regenerated twins and the specs that build
  them.
- `tests/eQuantic.UI.Web.Tests/Coverage/factory-knobs.baseline.txt`.
- The wiki's Upgrading page. `openspec/specs/component-factories`.
