## MODIFIED Requirements

### Requirement: A nameable is named and described by the parts that reach it on every target

A `LabelPart` SHALL name, and a `DescriptionPart` SHALL describe, the nearest nameable it reaches, by what its subtree
says, on every target. The nameables SHALL be a modal, open `Overlay`, an anchored panel whose `PanelRole` is
`AnchorPanelRole.Dialog`, a `Group`, a `LiveRegion`, a `TextEntry`, a `Pressable` whose `Role` is a checkbox, a radio
or a switch, and a combobox: an `Anchored` whose `PanelRole` is `AnchorPanelRole.Listbox` and whose anchor is a
`Pressable`, which carries a label of its own when that `Pressable` does.

A part SHALL reach the first ancestor that is a nameable container, or that holds exactly one nameable control outside
the part that no nearer part reached and that carries no label of its own. A description part SHALL also reach a control
that carries a label of its own when that control is the only nameable control its ancestor holds and no nearer part
reached it: a name and a description are two channels, so a field that names itself is still described by the part
beside it. A label part SHALL never reach a control that carries a label of its own. A part that has passed an ancestor holding a
nameable control, reached or not, SHALL reach only a nameable container from then on. Every `Overlay` and every anchored panel
SHALL be a scope, so a part inside a layer that is not a dialog, or outside every nameable, SHALL name and describe
nothing. An ancestor holding two nameable controls that no nearer part reached and that carry no label of their own
SHALL be refused, on every target, with the same message. Several parts
SHALL name or describe one nameable together, in reading order. A nameable with a label part SHALL be named by the part
over its own label, and by its label when its parts say nothing. A description part SHALL be read after the nameable's
own description.

On the web a part SHALL lower to a host with no role, which takes an id scoped by its path when it reaches a nameable,
and the nameable SHALL list the ids in `aria-labelledby` or `aria-describedby`. On Photon the nameable's stop SHALL be
named by the text under its label parts, and SHALL carry the text under its description parts as its `Description`. A
part SHALL be no stop of its own: what it holds SHALL be read where it stands. It SHALL add no geometry of its own. The
email realizer SHALL draw its child as it stands.

#### Scenario: A layer titled by a component, read on both targets

- **WHEN** a modal `Overlay` holding `Column(children: [LabelPart(Row(children: [Icon(Icons.Check),
  Text("Rename file")])), Text("The name is shared.")])` is read on the web through `ComponentTester` and on Photon through
  `PhotonHost.Semantics()`
- **THEN** both readings start with `Dialog "Rename file"`, followed by the static texts the part and the message hold

#### Scenario: A part beside a Label

- **WHEN** a modal `Overlay` whose `Label` is `Settings` holds `LabelPart(Text("Rename file"))`, and another holds
  `LabelPart(Text("Rename file") { ExcludeFromSemantics = true })`, each read on both targets
- **THEN** the first dialog is named `Rename file` on both, and the second `Settings` on both

#### Scenario: Two parts name one dialog

- **WHEN** a modal `Overlay` holds `LabelPart(Text("Step 2"))` and, later in reading order, `LabelPart(Text("Payment"))`
- **THEN** its dialog is named `Step 2 Payment` on both targets, and the web's dialog lists both parts' ids in
  `aria-labelledby`, in that order

#### Scenario: A part inside a part

- **WHEN** a modal `Overlay` holds `LabelPart(Row(LabelPart(Text("Rename")), Text("file")))`
- **THEN** its dialog is named `Rename file` on both targets, the inner part read once as words of the outer one, and
  the web's dialog lists the outer part's id alone in `aria-labelledby`

#### Scenario: A part names only the nearest dialog

- **WHEN** a non-modal `Overlay` holding `LabelPart(Text("Saved"))` stands inside a modal `Overlay` labelled `Editor`
- **THEN** the modal layer is named `Editor` on both targets, and the web writes no `aria-labelledby` on it

#### Scenario: A field named and described by the parts beside it

- **WHEN** a `Column` holds `LabelPart(Text("Email"))`, a `TextEntry` whose `Description` is `Required`, and
  `DescriptionPart(Text("We never share it."))`
- **THEN** the field is announced on both targets as a text field named `Email` and described by
  `Required We never share it.`

#### Scenario: A dialog's title beside a field that names itself

- **WHEN** a modal `Overlay` holds `LabelPart(Text("Rename file"))` and a `TextEntry` whose `Label` is `Name`
- **THEN** the dialog is named `Rename file` and the field `Name`, on both targets

#### Scenario: A group and a checkbox named by their parts

- **WHEN** a `Group` holds `LabelPart(Text("Shipping"))`, and a `Row` holds a checkbox `Pressable` with no label beside
  `LabelPart(Text("I accept the terms"))`
- **THEN** the group is named `Shipping` and the checkbox `I accept the terms`, on both targets

#### Scenario: A part beside two fields

- **WHEN** a `Column` holds `LabelPart(Text("Email"))` and two `TextEntry` nodes with no label
- **THEN** the web's lowering, the browser's and Photon's semantics each fail with the message that names the
  `LabelPart`, the column, the two controls, and tells the developer to give each field its own `Column` or `Group`

#### Scenario: A part outside every nameable

- **WHEN** `LabelPart(Text("Orders"))` is lowered on a page with no nameable
- **THEN** the web writes the host with no id, Photon announces only the static text `Orders`, and neither names
  anything by it

#### Scenario: A part the fields beside it left to a container

- **WHEN** a `Column` holds a `Column` of `LabelPart(Text("Contact"))` and `TextEntry { Label = "Name" }`, followed by a
  checkbox `Pressable` with no label, and the same column is held by a modal `Overlay`
- **THEN** the checkbox is named by nothing on either target, and the dialog around the second is named `Contact`

#### Scenario: A field in a table's cell

- **WHEN** a `TableViewport`'s cell holds `LabelPart(Text("Quantity"))` and a `TextEntry`, read on both targets
- **THEN** the text field is named `Quantity` on both, as it is outside a table

#### Scenario: A component a part writes into from above

- **WHEN** the browser lowers a page whose dialog is named by a title part its own component lowers
- **THEN** the title's component is marked reached into and draws again with the page, never alone, and a component
  whose part names a nameable inside it stays its own

#### Scenario: A field that names itself, described by the part beside it

- **WHEN** a `Column` holds a `TextEntry` whose `Label` is `Name` and `DescriptionPart(Text("Letters and digits."))`
- **THEN** the field is named `Name` and described by `Letters and digits.` on both targets

#### Scenario: A dialog's description in the node of a field that names itself

- **WHEN** a modal `Overlay`'s column holds `LabelPart(Text("Rename file"))`, `DescriptionPart(Text("The name is
  shared."))` and a `TextEntry` whose `Label` is `Name`
- **THEN** the dialog is named `Rename file` with no description, and the field is named `Name` and described by
  `The name is shared.`, on both targets

#### Scenario: A description beside two fields that name themselves

- **WHEN** a modal `Overlay`'s column holds `DescriptionPart(Text("Both are required."))` and two `TextEntry` nodes
  labelled `First` and `Last`
- **THEN** the dialog is described by `Both are required.`, neither field is described, and nothing is refused, on
  both targets

#### Scenario: A combobox named by the part beside it

- **WHEN** a `Column` holds `LabelPart(Row(children: [Icon(Icons.Map), Text("City")]))` and an `Anchored` whose panel
  role is a listbox and whose anchor is a `Pressable` with no label, read on both targets
- **THEN** the combobox is named `City` on both

#### Scenario: A combobox that names itself

- **WHEN** a modal `Overlay` holds `LabelPart(Text("Book a slot"))` and an `Anchored` listbox whose anchor `Pressable` is
  labelled `Arrival`
- **THEN** the dialog is named `Book a slot` and the combobox `Arrival`, on both targets

#### Scenario: A part beside a combobox and a field

- **WHEN** a `Column` holds `LabelPart(Text("When"))`, an unlabelled combobox and a `TextEntry` with no label
- **THEN** each producer refuses the part in the words it refuses two fields with

