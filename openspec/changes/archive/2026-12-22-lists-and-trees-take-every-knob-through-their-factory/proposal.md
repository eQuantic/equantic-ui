# Proposal

Closes #2145, a slice of #2122.

## Why

A list's row, a list built on demand, a list-detail, a table's cell and a tree could only be given part of their knobs
through an object initializer. A screen wrote `new ListItem(name) { Leading = Avatar(name), Selected = isOpen }`,
`new ListView(count, 44, RowFor) { Overscan = 5 }` or `new ListDetail(list, detail) { Placeholder = nothing }`, against
the rule that trees are written with factories, because the factories took none of those knobs.
`factory-knobs.baseline.txt` listed 13 of them in this family. The `ListView`, `TreeView`, `TableViewCell` and
`Navigable` factories reached 27 more only through a tail that set them after `new`, which kept the initializer as a
second door to the same knob (#2349). A factory parameter added after the prerelease label goes would be a removal
that `EqStableVersionRemovesNoContractMember` refuses until 2.0, so the family takes its final shape before 1.0.

## What Changes

- **Each knob is an optional constructor parameter, after the ones the constructor had, and the factory mirrors it**,
  the shape every slice of #2122 takes: `ListItem`'s `leading`, `trailing`, `leadingWidth`, `subtitleLines`, `selected`
  and `disabled`, `ListView`'s `width`, `height` and `overscan`, `ListDetail`'s `placeholder`, `listWidth` and
  `twoPaneFrom`, `TableViewCell`'s `rows`, `columns`, `role`, `selected`, `current` and `glide`, `Navigable`'s `label`,
  `role`, `hasHeaderRow`, `activeCell` and `onTextSearch`, and `TreeView`'s sixteen callbacks and values and its
  `width`. Each property loses its `init`, and nothing is kept beside the new shape. A positional call compiles
  unchanged.
- **The factory tails go**: each factory hands every knob on by position and sets nothing but the node's key after
  `new`. The properties that were already constructor parameters lose their `init` too (`ListItem.OnPressed`,
  `ListDetail.Title`, `Navigable.Rows`), so no knob of the family keeps a second door.
- **A kept tree takes its next config's knobs as it did**: `TreeView`'s properties are written by its constructor and by
  `AdoptConfig` alone, and `ExpandedKeys` stays the tree's own after its first build.
- **Every call site moves off the initializer**: the components that draw a table's cell or a navigable (`TableView`,
  `Calendar` and `TreeView`), the samples, the `dotnet new` templates and the tests pass the knobs by name, and the
  templates write `ListItem(…)` and `ListDetail(…)` without `new`.
- **The vocabulary's `Navigable` and `TableViewCell` take them positionally, in the C# order.** Their config object
  keeps only the node's own settings. The transpiled twins are written again.
- **The 13 lines leave `factory-knobs.baseline.txt`**, which the regenerator only shrinks.

Nothing draws or reads differently: the component parity fixture and the variant matrix stay as they were.

## Impact

- `eQuantic.UI.Primitives`: `Navigable`'s and `TableViewCell`'s constructors and properties (a contract break, in
  preview).
- `eQuantic.UI.Components`: `ListItem`, `ListView`, `ListDetail` and `TreeView`, their factories and the `Navigable`
  and `TableViewCell` factories.
- `eQuantic.UI.Runtime`: the vocabulary's `Navigable` and `TableViewCell`, the regenerated twins and the specs that
  build them.
- `eQuantic.UI.Templates` and the samples.
- `tests/eQuantic.UI.Web.Tests/Coverage/factory-knobs.baseline.txt`.
- The wiki's Upgrading, Components and Lists and Data pages. `openspec/specs/component-factories`.
