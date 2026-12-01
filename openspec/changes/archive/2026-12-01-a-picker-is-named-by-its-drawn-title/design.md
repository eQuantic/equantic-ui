## Context

#1916 made a `LabelPart` and a `DescriptionPart` name and describe the nearest nameable they reach, and listed the
nameable controls: a `TextEntry`, and a `Pressable` whose role is a checkbox, a radio or a switch. #1609 put the
fields' titles on those parts, narrowed the claim so a self-named control is still described by the part beside it,
and gave the fields and pickers `semanticLabel`. The pickers stayed outside: their trigger is a combobox, which is
neither kind of control, so #1609 drew a picker's title as a plain box and named the picker by its `semanticLabel`
or the SDK's word (its design, decision 8).

## How Flutter solves it

`DropdownButtonFormField` wraps its button in an `InputDecorator`, and the decoration's `label` is merged into the
button's semantics node, so the dropdown is named by its label like a text field. The combobox is no different from a
field there: it is the control the decoration names.

## Decisions

### 1. The combobox is the anchored node, not the pressable

What makes a pressable a combobox is the `Anchored` around it: a panel whose role is a listbox, and the pressable as
its anchor. That is how every producer writes the role already (the server's lowering and the browser's put
`role="combobox"` on the anchor's element when the panel is a listbox, Photon announces a `ComboBox` for a pressable
that is a listbox panel's anchor). So the nameable control is that anchored node, settled after its anchor is
lowered: its target is the anchor's element (on Photon the anchor's laid-out node, whose stop the semantics walk
announces), and it carries a label of its own when the anchor's `Pressable` has one. An anchored node whose anchor is
a text entry, the editable combobox, is already named through its entry and stays as it is.

### 2. A picker's title is a naming part

`TimePicker` draws its title above the combobox as a `LabelPart`, as a field draws its own, and its trigger carries
no label while the title names it, so the part reaches it. `semanticLabel` names it over the title (the trigger's
label, the title then a plain box), and a picker with neither keeps the SDK's word for choosing a time as its label.
`DateTimePicker` hands its time title and semantic label to its time half.

### 3. `Select` takes a title and a name that is not drawn

`Select`'s label was drawn above the field and named the combobox, the same two jobs `TextInput`'s label had before
#1609. It splits the same way: `title:` is drawn, a node, naming the combobox through its part, and `semanticLabel:`
is the name that is not drawn. `LabelHidden` becomes `TitleHidden`, refused with no `semanticLabel`, as a field's is.
A label of nothing but spaces was no label (#1988), and a title or a semantic label of nothing but spaces is none.

## Risks / Trade-offs

- **A combobox beside another control in one node.** A `LabelPart` that reaches a node holding a combobox and a field
  is refused, as one beside two fields is: the developer gives each its own `Column` or `Group`. No component of the
  catalog composes that.
- **A select's value and its name.** A select with neither title nor semantic label has no name, as it had no label
  before: what its field shows is its value, never its name.
