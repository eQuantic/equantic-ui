## Why

Closes #2061, a Task under #1548 (the inputs and pickers take the developer's content, builders and style), in
the 1.0.0 milestone. #1609 gave the fields a title that is a node, named through #1916's part, and left the pickers
out: a picker is a combobox, which no part reaches, so its drawn title does not name it. A `TimePicker` with a
visible title and no `semanticLabel` is announced by the SDK's "Choose a time", a spoken name that differs from the
visible one (WCAG 2.5.3, label in name), and #1609's documentation asks the app to repeat the title's words in
`semanticLabel`. A `Select` still takes its drawn label as a string, the one field of the family that does.

## What Changes

- **A combobox is a nameable control.** #1916's parts reach the anchored node whose panel is a listbox and whose
  anchor is a `Pressable`, the trigger a `Select`, a `TimePicker` and a `DateTimePicker`'s time half open their list
  from, on the three producers that settle the parts (the server's lowering, the browser's, Photon's semantics). One
  that carries a label of its own is claimed against the parts that name, as a field is since #1609.
- **A picker is named by its drawn title.** `TimePicker`'s and `DateTimePicker`'s time title is a naming part, so the
  picker is named by the words it draws, a component of the app's own included. `semanticLabel` still names it over
  the title, and the SDK's word names a picker with neither.
- **`Select` takes `title:`, `semanticLabel:` and `TitleHidden`**, as the fields do: `label:` becomes `title:` (a node,
  drawn above, naming the combobox through its part) and `semanticLabel:` (a string, never drawn), and `LabelHidden`
  becomes `TitleHidden`, refused with no `semanticLabel`.
- #1609's note in the pickers' documentation and the Upgrading page goes.

What a developer writes:

```csharp
Select(cities, chosen, onChanged: Choose, title: Row(children: [Icon(Icons.Map), "City"]))
TimePicker(arrival, onChanged: Arrive, title: "Arrival")   // named "Arrival", no semanticLabel needed
```

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `screen-reader-parity`: the combobox joins the nameable controls.
- `catalog-customization`: a picker's title names it, and a select takes a title and a name that is not drawn.

## Impact

- **The naming parts' three producers** (`NamingParts` and `WebLoweringVisitor`, `naming-parts.ts` and the
  browser's lowering, `NamedByParts` on Photon): the combobox is a control, the same rule on each.
- **Components** (`eQuantic.UI.Components`): `Select`, `TimePicker`, `DateTimePicker` and their factories. The
  public surface moves: `Select`'s widened constructor declares its new signature and retires its old one.
- **Runtime**: the components' transpiled twins, regenerated; `naming-parts.ts` and the lowering, written by hand.
- **eqc, the SDKs, the templates**: untouched.
- **Docs**: the wiki's Components and Upgrading pages in every language they are written in; a ledger entry.

A break, in preview: `Select(label:)` → `title:` for what is drawn and `semanticLabel:` for a name that is not;
`Select.LabelHidden` → `TitleHidden`, with a `semanticLabel`. A call that passed a select's label positionally
compiles unchanged.

## Principles

- **1, never a platform artifact**: a picker's title with an icon is C#, and the reader hears it.
- **4, written once**: the parts are settled by the same rule on the three producers.
- **6, Flutter**: `DropdownButton`'s semantics take their label from the decoration around it, as a field's do.
- **13, break freely in preview**: `Select(label:)` goes, with no alias kept.
