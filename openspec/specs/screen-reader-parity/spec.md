# screen-reader-parity Specification

## Purpose
A screen reader hears the same component the same way on every target: the same roles, names, states and
order, whether the web realizer lowered it to the DOM or Photon to its accessibility tree. Each requirement
here is a place where the two used to part, and `SemanticsParityTests` holds the rest of the vocabulary to
the same rule against a baseline that may only shrink.

## Requirements

### Requirement: A closed tooltip is out of the reading order

A tooltip that is not showing SHALL be hidden from assistive technology on every target, and SHALL stay
its trigger's description. It SHALL be exposed while it shows, on hover and on keyboard focus.

#### Scenario: A tooltip at rest on the web

- **WHEN** a page holds a `Tooltip` over a button, neither hovered nor focused
- **THEN** a reader walking the page meets the button and not the tooltip's text as a line of its own,
  and hears the tooltip's text as the button's description

#### Scenario: A tooltip on Photon

- **WHEN** the same tooltip is realized on Photon
- **THEN** a reader hears nothing of it until it shows, as on the web

### Requirement: A field's message is announced once and read once

A text field's helper or error line SHALL be a live region on every target, present from the first frame,
so a message that appears in it is announced once. A reader walking the page SHALL meet the message once,
and the field SHALL still be described by it.

#### Scenario: An error appears

- **WHEN** a `TextInput` that held no message is given `error: "Required"`
- **THEN** its message line, a live region on the web and on Photon, announces "Required" once

#### Scenario: A field with a message on the web

- **WHEN** a page holds a `TextInput` with `error: "Required"`
- **THEN** a reader walking the page meets "Required" once, in the message line, and the field is
  described by it

### Requirement: A code surface is read as a field holding its text

A code surface SHALL be read as one field whose value is what its model says a reader hears it hold,
`ICodeSurfaceModel.Reading`, on every target, and the text it draws SHALL NOT be read as lines beside that
field. On the web the field's selection SHALL stand where the model's caret and selection stand. A
spreadsheet's field SHALL hold what the grid says now. Where the page's primary pointer is coarse, the web's
door SHALL hold nothing, because a phone's keyboard edits the text around its caret.

#### Scenario: A code editor's caret moves

- **WHEN** a code editor's caret stands on a line of a long file
- **THEN** the field holds that line and the lines around it, and on the web its selection is the caret

#### Scenario: The name box at rest

- **WHEN** a spreadsheet's name box shows the active cell's address
- **THEN** a reader hears a field holding that address, and no line of text beside it

#### Scenario: An input method composes in a code editor on the web

- **WHEN** an input method's composition is open in the door
- **THEN** nothing moves the door's selection, and after the commit the door holds the reading again

#### Scenario: A code editor under a finger

- **WHEN** a page whose primary pointer is coarse draws a code editor
- **THEN** its door holds no text, and typing reaches the document as it did before

### Requirement: A labelled group is named and then walked into on every target

A `Group` node SHALL be announced as a group named by its `Label`, after which what it holds SHALL be
read in order: on the web a `role="group"` element carrying `aria-label`, on Photon a
`SemanticRole.Group` node with that label, followed by the nodes of its child. A `Group` whose label is
empty SHALL still be a group, with no name, on both targets. It SHALL add no geometry of
its own: its host on the web takes the child's fill and cap, and Photon lays it out as the web sizes that
host. A `Text` marked `ExcludeFromSemantics` SHALL be drawn and never read on both targets, and no part
of a control's derived name, unless a run of it links somewhere, in which case it SHALL be read.

#### Scenario: A grouped Select read on both targets

- **WHEN** `new Select(["Lisboa"], 0, groups: [new OptionGroup("A seguir", ["Braga"])])` is opened and
  read on the web through `ComponentTester` and on Photon through `PhotonHost.Semantics()`
- **THEN** both readings are, after the combobox, `Option "Lisboa"`, `Group "A seguir"` and
  `Option "Braga"`, in that order, the heading read once as the group's name, with `Selected` true on
  `Lisboa` alone

#### Scenario: A group outside a Select

- **WHEN** `Group(Column(children: [Text("Delivery"), Checkbox(…)]), label: "Shipping")` is laid out on
  Photon
- **THEN** its semantics hold a `SemanticRole.Group` node labelled `Shipping`, followed by the static text
  `Delivery` and the checkbox, and the group's bounds are the column's

#### Scenario: A group with no name

- **WHEN** `Group(Column(children: [Text("Delivery")]))` is lowered on the web and laid out on Photon
- **THEN** the web writes a `role="group"` host with no `aria-label`, and Photon announces a
  `SemanticRole.Group` node with no label, followed by the static text `Delivery`

#### Scenario: A control's name leaves out the text a reader passes over

- **WHEN** a `Pressable` holding `Text("Shipping") { ExcludeFromSemantics = true }` and `Text("Free")` is
  read on the web through `ComponentTester` and on Photon through `PhotonHost.Semantics()`
- **THEN** both name the button `Free`

### Requirement: A tree and its items are read with their level and place on every target

A `Navigable` whose role is `Tree` SHALL be announced as a tree named by its `Label`, after which its
items SHALL be read in order. A `Pressable` whose role is `TreeItem` SHALL be announced as a tree item,
with its `Expanded` and `Selected` states and, when it carries a `TreePlace`, its level, its position in
its set and the set's size: on the web a `role="treeitem"` element (never a `<button>`) with
`aria-level`, `aria-posinset`, `aria-setsize`, `aria-expanded` and `aria-selected`, inside a
`role="tree"` host whose items are not wrapped in rows; on Photon a `SemanticRole.TreeItem` node carrying
the same `TreePlace`, after a `SemanticRole.Tree` node. On macOS the item SHALL be an outline row whose
disclosure level is its level less one.

#### Scenario: A two-level tree read on both targets

- **WHEN** a `Navigable` with role `Tree` labelled `Files` holds a tree item `src` (level 1, 1 of 1,
  expanded) and a tree item `App.cs` (level 2, 1 of 1, selected), and is read on the web through
  `ComponentTester` and on Photon through `PhotonHost.Semantics()`
- **THEN** both readings are `Tree "Files"`, `TreeItem "src"` (level 1, 1 of 1, expanded) and
  `TreeItem "App.cs"` (level 2, 1 of 1, selected), in that order

#### Scenario: The server and the browser write the same tree

- **WHEN** the same tree is lowered by the server's realizer and by the browser's twin
- **THEN** both write a `role="tree"` host with `tabindex="0"`, `aria-activedescendant` naming the
  active item's id, and `div` tree items carrying the same ids and attributes

### Requirement: A merged subtree is heard as one stop on every target

A `MergeSemantics` node SHALL be heard as ONE stop. When a control is among the stops its subtree would make,
the stop SHALL be the first control, with that control's role, value and states, and activating it SHALL press
that control on every target; a later control SHALL stay a stop of its own, after the merged one. With no
control the stop SHALL be a group, and nothing inside it SHALL be a stop of its own. It SHALL add no geometry of
its own.

A container inside it, a `Group`, a `LiveRegion` or an `Adjustable` that is a set of radios or a tab list, SHALL be no
stop of its own while it holds no control, on any target, whoever named it, with a heading level and without: on the web
the merge SHALL hide it with the words it holds. On the web a container that holds a control SHALL keep its role and its
name around that control, since hiding it would hide the control with it.

#### Scenario: A switch beside its label

- **WHEN** `MergeSemantics(Row[Text("Wi-Fi"), Switch(true, onChanged)])` is read on Photon through
  `PhotonHost.Semantics()` and on the web through `ComponentTester`
- **THEN** both readings are one stop, `Switch "Wi-Fi"`, checked, and activating it on Photon or tapping it on
  the web calls `onChanged`

#### Scenario: Read content with no control

- **WHEN** `MergeSemantics(Row[Icon(Check, label: "Paid"), Text("Total"), Text("42 EUR")])` is read on both
  targets
- **THEN** both readings are one stop, `Group "Paid Total 42 EUR"`

#### Scenario: Two controls

- **WHEN** `MergeSemantics(Row[Text("Volume"), Slider(0.5), Button("Mute")])` is read on both targets
- **THEN** both readings are `Slider "Volume"` and then `Button "Mute"`

#### Scenario: A container with no control in it

- **WHEN** `MergeSemantics(Row[Group(Text("Monthly")) { Label = "Plan" }, Text("Billing")])` is read on both targets, or
  the same with a `LiveRegion` or a radio group, or named by `LabelPart(Text("Plan"))` inside it in place of the label
- **THEN** both readings are one stop, `Group "Plan Monthly Billing"`, and with a heading level one heading of that name

#### Scenario: A container that holds a control

- **WHEN** the browser lowers a merge around a `Group` that holds `LabelPart(Text("Plan"))` and a button
- **THEN** the group keeps `role="group"` and its name, `Plan`, and is not hidden

### Requirement: A merged stop is named by what its subtree says

A merged stop's name SHALL join, in reading order, the names of the stops its subtree would make, the merged
control's own in its place and a later control's left out. A container's name SHALL be the one it is heard by outside a
merge: its author's label, unless a part inside it names it, whose words are read where they stand and once. What a reader passes over, a `Text` marked
`ExcludeFromSemantics` or an `ExcludeSemantics` subtree, SHALL be no part of it. On the web the name SHALL be
computed by the browser from the parts the merge hides, so it follows their content.

#### Scenario: The merged name leaves out what a reader passes over

- **WHEN** `MergeSemantics(Row[ExcludeSemantics(Text("JD")), Text("Initials") { ExcludeFromSemantics = true },
  Text("Jane Doe")])` is read on both targets
- **THEN** both readings are one stop, `Group "Jane Doe"`

#### Scenario: A container named twice

- **WHEN** a merge holds a `Group` whose `Label` is `Settings` around `LabelPart(Text("Plan"))` and `Text("Monthly")`,
  beside `Text("Billing")`
- **THEN** both targets name the stop `Plan Monthly Billing`, and `Settings Monthly Billing` when the part says nothing

### Requirement: An excluded subtree is heard by no one on every target

An `ExcludeSemantics` node whose `Excluding` is true SHALL leave its whole subtree out of what a reader hears on
every target, controls included, and SHALL change nothing a person does with it: a control inside SHALL still
take a press and a Tab stop. With `Excluding` false its subtree SHALL be read as if the node were not there, and
the node SHALL stay in the tree. It SHALL add no geometry of its own.

#### Scenario: Decoration beside what is read

- **WHEN** `Row[ExcludeSemantics(Row[Icon(label: "Done"), Text("Decoration")]), Text("Shown")]` is read on
  both targets
- **THEN** both readings are `StaticText "Shown"` alone, and with `Excluding = false` they are `Image "Done"`,
  `StaticText "Decoration"` and `StaticText "Shown"`

#### Scenario: A control inside an exclusion

- **WHEN** `ExcludeSemantics(Pressable(Text("Hidden"), onPressed))` is laid out on Photon
- **THEN** its semantics are empty, the pressable is still a focus stop, and activating it calls `onPressed`

### Requirement: A select is named by its label on every target

A `Select` given a label SHALL be announced as a combobox named by it, with the choice it shows as its value, on the web and on Photon alike. Its label SHALL be drawn above the field and left out of the reading, so the words are heard once. With the label left out of the drawing for a form that draws its own, the field SHALL still be named by it. A select with no label SHALL have no name, never the choice it shows, and a label that is empty or only spaces SHALL be no label: nothing drawn above the field, and no name.

#### Scenario: A labelled select

- **WHEN** a `Select` labelled "City" showing "Lisbon" is read on the web and on Photon
- **THEN** both read one combobox named "City" whose value is "Lisbon"

#### Scenario: The label left to the form

- **WHEN** the same select sets `LabelHidden`
- **THEN** nothing is drawn above the field, and both targets still read a combobox named "City" whose value is "Lisbon"

#### Scenario: Open

- **WHEN** the labelled select's list is open
- **THEN** both targets read the combobox named "City", expanded, then its options, alike

#### Scenario: A label of nothing but spaces

- **WHEN** a `Select` labelled with spaces showing "Lisbon" is read on the web and on Photon
- **THEN** nothing is drawn above the field, and both read one combobox with no name whose value is "Lisbon"

### Requirement: A field that fails its validation says so as its state

A text field or a code surface whose value fails its validation SHALL say so as its state, never in its name: `aria-invalid` on the web, `SemanticNode.Invalid` on Photon. The macOS shell SHALL report it as `AXInvalid`, and the Android shell as the node's content-invalid flag. On iOS, whose public accessibility API has no such state, the field's message SHALL be what tells the reader, announced by the field's live region when it appears.

#### Scenario: An invalid field on both targets

- **WHEN** a `TextInput` labelled "Email" is given `error: "Enter a whole address"`
- **THEN** the web and Photon both read one text field named "Email" that is invalid

#### Scenario: A valid field

- **WHEN** the same field has no error
- **THEN** both targets read it as not invalid

#### Scenario: AppKit

- **WHEN** the macOS shell builds the elements of an invalid field and a valid one
- **THEN** AppKit answers `AXInvalid` "true" for the first and "false" for the second, and every other attribute as it did

#### Scenario: An invalid code surface on both targets

- **WHEN** a code surface labelled "Name box" is invalid
- **THEN** the web's door carries `aria-invalid="true"` and Photon's code field is invalid, and both are still named "Name box"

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

- **WHEN** a `Column` holds a `Column` of `LabelPart(Text("Contact"))` and `TextEntry(label: "Name")`, followed by a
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

### Requirement: A part named by its author is one picture on every target

A `Semantics` node whose `Label` is not empty SHALL be heard as ONE stop, an image named by its `Label`, with the
part's bounds, and nothing in its subtree SHALL be a stop of its own. On the web its host SHALL carry `role="img"` and
the label as its `aria-label`, in the server's lowering and in the browser's alike. With an empty `Label` the node SHALL
be read as if it were not there, with no role on its web host. It SHALL add no geometry of its own. Inside a
`MergeSemantics`, its label SHALL be one of the names the merged stop joins, on every target.

#### Scenario: A glyph and a decoration

- **WHEN** `Row[Semantics(Row[Icon(Mail), Box(8×8)], label: "Home"), Text("Shown")]` is read on Photon through
  `PhotonHost.Semantics()` and on the web through `ComponentTester`
- **THEN** both readings are `Image "Home"` and then `StaticText "Shown"`, the image wider than the glyph alone, and
  the web's markup names the part on a host with `role="img"`

#### Scenario: What the part draws is not heard besides its name

- **WHEN** `Semantics(Row[Text("★★★★☆"), Icon(Info, label: "More")], label: "Four of five")` is read on both targets
- **THEN** both readings are one stop, `Image "Four of five"`

#### Scenario: An empty label

- **WHEN** `Semantics(Row[Text("Draft")])` with no label is read on both targets
- **THEN** both readings are `StaticText "Draft"`, and the web's host carries no role

#### Scenario: Inside a merge

- **WHEN** `MergeSemantics(Row[Semantics(Row[Icon(Warning), Box(8×8)], label: "Warning"), Text("Disk almost
  full")])` is read on both targets
- **THEN** both readings are one stop, `Group "Warning Disk almost full"`

### Requirement: A merged subtree can be one heading

A `MergeSemantics` node SHALL take `headingLevel` as a constructor parameter (`int?`, default null), which its factory
mirrors; null is the merge as it is today, and a level outside 1 to 6 SHALL be refused by the constructor. With a level above 0 the merged stop SHALL be ONE heading of that level, named as every merged stop is named
(the joined names of what its subtree says, an image's label included), and never a control: a control inside it
SHALL stay a stop of its own, after the heading, and be no part of the heading's name. On Photon the stop SHALL be a
`StaticText` carrying the level, which every bridge reports as the platform's heading. On the web the merge's host
SHALL be the heading, named by the parts it hides: an `h{level}` when every element its child lowered to is phrasing
content (a `span`, an `a`, a `br`, an `img`, an `svg` with its descendants), and a `div` with `role="heading"` and
`aria-level` otherwise, decided from the realizer's own output, and the same on the server and in the browser.
No `Text` inside SHALL be a heading of its own unless it names a level itself.
A merge none of whose parts says anything SHALL be no heading on any target: the web SHALL write neither the heading's tag
nor its role and level, and what the merge draws SHALL not change. A name of spaces says nothing. The words of a linked
run are the words of the text that holds it: they name the heading, and the link stays a stop after it. A group its
author named, and a part named over a control, name the heading by that name. The web SHALL hide none of the three while
it holds a control, since that would hide the control with it, and SHALL hide a named group that holds none, so a reader
does not hear its name again. What an inner merge already made one control of SHALL name no heading around it, and a
control inside a part its author named makes no such control, since Photon hears the part whole.

#### Scenario: Two texts are one heading

- **WHEN** `MergeSemantics(Row[Text("Acme"), Text("beta", TypeRole.Caption)], headingLevel: 1)` is read on
  Photon through `PhotonHost.Semantics()` and on the web through `ComponentTester`
- **THEN** both readings are exactly one heading, `StaticText "Acme beta" (level 1)`, and the web has one element with
  `role="heading"` and `aria-level="1"` and no `h1`, since the row lowered to a `div`

#### Scenario: A text is an h1

- **WHEN** `MergeSemantics(Text("Inbox"), headingLevel: 1)` is lowered on the server and in the browser
- **THEN** both write one `h1` named "Inbox" around the text's `span`, and Photon reads `StaticText "Inbox" (level 1)`

#### Scenario: An image alone is a heading named by its label

- **WHEN** `MergeSemantics(Image(logo, label: "Acme"), headingLevel: 1)` is read on both targets
- **THEN** both readings are one level-1 heading named "Acme", an `h1` on the web

#### Scenario: A control inside a heading stays a control

- **WHEN** `MergeSemantics(Row[Text("Inbox"), IconButton(Icon(Icons.Close), "Close")], headingLevel: 2)` is
  read on both targets
- **THEN** the readings are `StaticText "Inbox" (level 2)` and then `Button "Close"`, and pressing the button calls
  its handler

#### Scenario: A title with nothing to say

- **WHEN** `AppBar("", leading: IconButton(Icon(Icons.ChevronLeft), "Back"))` is read on both targets
- **THEN** both readings are `Button "Back"` alone, and the web has no `h1` and no `role="heading"`
- **AND** a title of spaces reads the same

#### Scenario: A title made only of controls

- **WHEN** `MergeSemantics(Row[Button("Choose an account")], headingLevel: 1)` is read on both targets
- **THEN** both readings are `Button "Choose an account"` alone, and the web writes no `role="heading"` and no `aria-level`

#### Scenario: A title that is a link

- **WHEN** `MergeSemantics(Text("", spans: [TextRun("Acme", destination: "/home")]), headingLevel: 1)` is read on both
  targets
- **THEN** both readings are `StaticText "Acme" (level 1)` and then `Link "Acme"`, and the web hides neither

#### Scenario: A title its author named over a control

- **WHEN** `AppBar(Semantics(Link("/", Image(logo)), label: "Acme"))`, or the same with a `Group`, is read on both
  targets
- **THEN** both readings start with `StaticText "Acme" (level 1)`, and the web does not hide the part

#### Scenario: A named group with no control in it

- **WHEN** `AppBar(Group(Image(logo), label: "Acme"))` is read on both targets
- **THEN** both readings are `StaticText "Acme" (level 1)` alone

#### Scenario: A picture named with spaces

- **WHEN** a heading merge holds `Image(logo, label: "  ")` alone
- **THEN** neither target reads a heading or a picture

#### Scenario: What an inner merge took

- **WHEN** a heading merge holds a merge with no level around `Text("", spans: ["Welcome to ", link "Acme"])`
- **THEN** both targets read the link and no heading, and the web names the link "Welcome to Acme"
- **AND** a merge with no level around a named group over a button gives the heading around it no name either
- **AND** a merge with no level around `Semantics(Link("/", Image(logo)), label: "Acme")` leaves the heading around it
  named "Acme"

#### Scenario: A level outside the six is refused

- **WHEN** C# writes `MergeSemantics(child, headingLevel: 7)` or `headingLevel: 0`, or the twin is handed either
- **THEN** both throw, naming the range 1 to 6

### Requirement: A stop's description is heard after its name on every shell

A shell with an accessibility bridge SHALL hand a `SemanticNode`'s `Description` to its platform, so a screen reader
reads it after the node's name and state, as a browser reads `aria-describedby`: macOS as the element's
`accessibilityHelp`, iOS as its `accessibilityHint`, and Android as a text field's hint text, after the label the hint
already carries, and as any other node's tooltip text from API 28. A node nothing describes SHALL carry none, and an
element whose node is no longer described SHALL lose what it carried.

#### Scenario: AppKit hears the description

- **WHEN** the semantics tree holds a button named `Card` described as "Press Space to pick it up."
- **THEN** its AppKit element answers `accessibilityHelp` with "Press Space to pick it up."

#### Scenario: A description that goes is taken away

- **WHEN** the same node is read again with no description
- **THEN** the same AppKit element answers `accessibilityHelp` with nothing

### Requirement: A code surface is described by its description

A code surface's description SHALL be heard after its name and value on every target, as a text field's is: on
the web its door SHALL carry an `aria-describedby` naming a hidden element that holds the description, present
from the first paint whether or not there is one, on the server's first pass and in the runtime alike; on
Photon the code field's node SHALL carry it as its description. A code surface with no description SHALL carry
none.

#### Scenario: A described code surface on both targets

- **WHEN** a code surface labelled "Name box" has the description "Reference isn't valid"
- **THEN** on the web its door's `aria-describedby` names a hidden element whose text is "Reference isn't
  valid", and on Photon its code field's description is "Reference isn't valid"

#### Scenario: No description

- **WHEN** the same surface has no description
- **THEN** its door carries no `aria-describedby`, the hidden element is still there and empty, and Photon's
  code field carries no description

### Requirement: Only the latest render's reading reaches a surface's door

After a render of a code or sheet surface, the surface's assistive door SHALL be handed that render's text and caret,
and a read scheduled by an earlier render of the same surface and door SHALL write nothing once a later render has
scheduled its own.

#### Scenario: Two renders within 48 ms

- **WHEN** a surface renders twice within 48 ms, as on consecutive keystrokes
- **THEN** at every step until both renders' reads have run, the door holds either the earlier reading or the later
  one, never the earlier after the later, and it ends with the later render's text and caret

### Requirement: A name read from content takes the name a part's author gave it

Where a control with no label of its own is named by what it holds, and where a `LabelPart` or a `DescriptionPart`
names or describes by the words it holds, a part its author named SHALL give that name and nothing it holds, on every
target, as a browser takes a child's `aria-label` or an image's `alt`: a `Semantics` or a `Group` with a label, and an
`Icon`, an `Image`, a `Vector` or a `Drawing` with one. What a reader passes over SHALL give nothing.

#### Scenario: A button that holds a labelled icon

- **WHEN** `Pressable(Icon(Icons.Close, label: "Close"))` with no label is read on Photon and through the web harness
- **THEN** both read a button named "Close"

#### Scenario: A button that holds a named part

- **WHEN** `Pressable(Semantics(Text("x"), label: "Close"))` with no label is read on both targets
- **THEN** both read a button named "Close", and the "x" the part hides is not in its name

#### Scenario: A dialog named by a part that holds a named part

- **WHEN** a modal `Overlay`'s `LabelPart` holds `Icon(Icons.Search, label: "Rename")` or
  `Semantics(Text("x"), label: "Rename")`, and its `DescriptionPart` holds a part named "Letters only"
- **THEN** both targets read a dialog named "Rename" and described as "Letters only"

#### Scenario: Words beside a part a reader passes over

- **WHEN** `Pressable(Row[Text("Save"), ExcludeSemantics(Text("hidden"))])` with no label is read on both targets
- **THEN** both read a button named "Save"

### Requirement: A pressable around one control is that control

A `Pressable` whose content is one other pressable that is not a tree item, through the boxes and the components that
only hold it, which what a panel hangs from is not, SHALL be read as that control and only that control, on every target: one stop, the control's role,
named by the pressable's label when it has words or by the control's own, with the pressable's state (`Expanded`) and
the popup an anchored panel gives it. On the web that control is the element the inner pressable lowers to, a
`<button>` or the span of one that yielded to a control of its own, and it also carries the description a tooltip
around the pressable gives it (`aria-describedby`): the wrapper SHALL keep the press, which the control's click reaches
as it bubbles, and SHALL take no role and no place in the Tab order. A link or a drawing's input shape SHALL be lent
nothing, since it is no pressable and its keyboard does not reach the wrapper's press. On Photon the stop SHALL carry
the wrapper's id, whose press it is. A key on the focused stop or a reader's activation SHALL run the control's press and
then the wrapper's, as the web clicks the control and the click reaches the wrapper (#2494). A tap or a pointer's release
SHALL run the presses from what it lands on out: both on the control, and the wrapper's alone on what the wrapper shows
around it. The wrapper SHALL be the one around the place that was pressed, since one pressable object may stand in two.
The pair SHALL hold the keyboard at its one stop: a pointer that presses the control SHALL leave the focus there, and a
wrapper with no press of its own around a control that has one SHALL be a stop, which runs the control's. A pair whose
control may not take the keyboard (`CanRequestFocus = false`) SHALL be no stop, whatever presses the wrappers have, and a
pointer that presses it SHALL NOT bring the keyboard to it. The control that decides SHALL be the innermost one: a wrapper
that may not take the keyboard itself, the outermost one or one in between, SHALL be read as the control all the same and
SHALL NOT take the pair out of the Tab order when the control may take it (#2646). A pointer that presses the control SHALL
then leave the focus on the pair, and one that presses what such a wrapper shows around it, another wrapper inside it
included, SHALL leave the focus where it was. A pressable that may not take the keyboard and is not the one control it holds,
a menu's item, SHALL keep every press inside it from moving the focus, on both targets, but for a press in a field,
which takes it (#1812, #2747).
Where a wrapper stands around another, every press SHALL run from the control out, and the outermost one's label, state
and id SHALL stand, an inner one filling only what those around it left unsaid (#2492).

#### Scenario: A menu's icon button

- **WHEN** `Menu(IconButton(Icon(Icons.Info), "Help"), items)` is read through the web harness and through
  `PhotonHost.Semantics()`
- **THEN** both read one button, "Help", collapsed, and the web's markup holds no `role="button"` wrapper and one
  `<button aria-haspopup="menu">`

#### Scenario: Activating a menu's icon button that has a press of its own

- **WHEN** a `Menu` around an `IconButton` with its own press is focused on Photon and takes Enter, or is tapped
- **THEN** the icon button's press runs and the menu opens, as one click does on the web

#### Scenario: A card's padding around its one control

- **WHEN** a pressable card holds one control inside its padding, and is tapped in its corner and then on the control
- **THEN** the corner runs the card's press alone, and the control runs its own and then the card's, on both targets

#### Scenario: Tab after a click on a menu's icon button

- **WHEN** a menu's icon button that stands between two buttons is clicked on Photon, and Tab is pressed
- **THEN** the click leaves the focus on the node the semantics name, and Tab goes on to the button after it

#### Scenario: A pressable with no press of its own

- **WHEN** a pressable labelled `Help` with no press stands around an icon button that has one, and Tab and Enter are pressed
- **THEN** Tab reaches the one stop, and Enter runs the icon button's press, on both targets

#### Scenario: A pressable around a control that may not take the keyboard

- **WHEN** a pressable with a press of its own stands around a pressable whose `CanRequestFocus` is false
- **THEN** Tab passes the pair by on both targets, and a tap on the control runs its press and then the wrapper's

#### Scenario: A pressable that may not take the keyboard around a button that may

- **WHEN** a card whose `CanRequestFocus` is false, with a press of its own and padding, stands around a button between two
  other buttons
- **THEN** Tab stops at the pair, Enter and a press on the button run the button's press and then the card's, the press
  leaves the focus on the pair, and a press on the padding runs the card's alone and leaves the focus where it was, on both
  targets

#### Scenario: A wrapper in between, inside one that may not take the keyboard

- **WHEN** a pressable with padding stands around a button, inside a pressable whose `CanRequestFocus` is false, and the
  padding is pressed
- **THEN** the focus stays where it was, on both targets, and a press on the button leaves it on the pair

#### Scenario: A button drawn in a menu's item

- **WHEN** a menu's item whose content holds a text and a button is pressed on that button
- **THEN** the button's press runs and the item's does not, and the keyboard stays on the menu's trigger, on both targets

#### Scenario: Two pressables around one button

- **WHEN** a pressable labelled `Outer` stands around a pressable labelled `Inner` around an icon button, each with a
  press of its own, and the button is activated by a key, by a reader or by a tap on Photon
- **THEN** the button's press runs, then the inner pressable's, then the outer one's, and both targets name the one
  button `Outer`

### Requirement: What a page says once is not left on it

On the web, a move of a spreadsheet and a step of a keyboard's carry SHALL be said through a polite live region that holds
the words only while they are said: half a second after the last words are written the region SHALL be empty, so a reader
who walks the page meets none of them.

#### Scenario: A step of a carry

- **WHEN** the reader hears that a carried item is at position 2 of 4, and half a second passes
- **THEN** the page's live region is empty

#### Scenario: Two steps in a row

- **WHEN** a second step is said 400 milliseconds after the first
- **THEN** the region holds the second step for its own half second

### Requirement: The steps of a keyboard's carry are heard from the first one

On the web, the polite live region the steps of a keyboard's carry are said through SHALL be in the page, empty, from the
moment the focus is on an item the keyboard can carry, before the key that picks the item up. It SHALL stand inside the
modal dialog the item is in, and at the page's root for an item that is in none. An item that had the focus before the
page's code ran SHALL have its region, and the description that names its keys, once the page is alive.

#### Scenario: The first step

- **WHEN** the focus comes to card `a` of a sortable list, and the person presses Space
- **THEN** an empty region with `aria-live="polite"` was in the page before the key, and the same element says that `a` was
  picked up

#### Scenario: A list in a modal dialog

- **WHEN** a sortable list stands in an element with `aria-modal="true"`, the focus comes to its card `a`, and the person
  presses Space and ArrowDown
- **THEN** the steps are said through a region that is a child of that element, and the page's own region says nothing

#### Scenario: A card focused before the page is alive

- **WHEN** the person stands on a card the server drew, and the page's code runs after
- **THEN** the region is in the page, empty, and the card is described by its list's instructions

### Requirement: A part keeps naming across a merge

What a `LabelPart` names or a `DescriptionPart` describes SHALL keep that name and that description when a
`MergeSemantics` is inside the part, around it, or around the nameable, on every target. On the web, where a merge hides
the words it reads and a hidden word inside an element an id points at is not read, the nameable SHALL list the ids of the
words themselves in place of the part's, in reading order: each part the merge hid, and what stands beside it, an element
whole. What an author left out of the reading SHALL stay out. A control a part names that is no stop of the merge SHALL be
heard under that name, and the merged control SHALL say the words of its part once: where they stand when the part is
inside the merge, and last when it is outside.

#### Scenario: A dialog titled by a merge

- **WHEN** a modal `Overlay` holds `LabelPart(MergeSemantics(Row[Text("Rename"), Text("file")]))`, with a heading level or
  without
- **THEN** its dialog is named `Rename file` on both targets

#### Scenario: A second control named by the part beside it

- **WHEN** a merge holds a button "Send" and, after it, a checkbox with `LabelPart(Text("Weekly"))` beside it
- **THEN** both readings are `Button "Send Weekly"` and then `Checkbox "Weekly"`

#### Scenario: The merged control named by a part

- **WHEN** a merge holds a checkbox, `LabelPart(Text("I accept"))` beside it and `Text("the terms")`
- **THEN** both readings are one stop, `Checkbox "I accept the terms"`, and `Checkbox "the terms I accept"` when the part
  stands outside the merge

### Requirement: A merge says each word once

What a `MergeSemantics` reads SHALL be heard once, in the merged stop's name, where it stands, on every target:

- a `DescriptionPart` inside the merge that describes the merged control is read in its place, and the control has no
  description made of it. One outside the merge still describes the control, and one inside the control's own content does
  both, as it does with no merge.
- a run that links inside a `Text` is read among that text's words, and stays a stop of its own unless it is the merged
  control.
- a part that names nothing for the merge to read, blank or a control alone, takes nothing from what it names: the
  container or the control it reaches says the name it has without it.
- a merge around another merge reads what the inner one read, in the same order, and a merged control says its own words
  in their place among them, whatever makes them: a control whose content is a merge says the words of that merge.
- what its author named inside a part or a merge, a labelled `Group` in a `LabelPart` or a `Semantics` around a link, says
  that name alone there, as it does with no merge, and none of the controls in it is taken for the merged one.
- a control with nothing beside it in the merge is heard as it is with no merge.

What stands over the page, an `Overlay`'s dialog or an open `Anchored` panel, SHALL be no part of the name of a merge it is
written in, and its stops SHALL stay its own. On the web a table that holds the merged control SHALL keep its roles, its
cells' included.

On the web, when a component inside a part draws again, what the part names or describes SHALL list the words as they are
after it.

#### Scenario: A setting with its name, what it does and its switch

- **WHEN** a merge holds `LabelPart(Text("Wi-Fi"))`, `DescriptionPart(Text("Connects by itself"))` and a checkbox
- **THEN** both readings are one stop, `Checkbox "Wi-Fi Connects by itself"`, with no description

#### Scenario: A consent whose text links

- **WHEN** a merge holds a checkbox, a `LabelPart` around a `Text` whose runs are "I accept the " and the link "terms", and
  `Text("today")`
- **THEN** both readings are `Checkbox "I accept the terms today"` and then `Link "terms"`

#### Scenario: A group named by a button alone

- **WHEN** a merge holds a `Group` whose `Label` is `Plan` around `LabelPart(Pressable(Text("Monthly")))`
- **THEN** the merged stop is `Button "Plan Monthly"` on both targets

#### Scenario: A button whose words are a merge

- **WHEN** a merge holds a `Pressable` around `MergeSemantics` of `Text("Terms")` and `Text("of use")`, and then
  `Text("today")`
- **THEN** both readings are `Button "Terms of use today"`

#### Scenario: A named group in the part that names a control

- **WHEN** a merge holds a checkbox and a `LabelPart` around `Text("Backup")` and a `Group` whose `Label` is `Plan`, which
  holds `Text("Monthly")` and a button `Change`
- **THEN** the merged stop is `Checkbox "Backup Plan Monthly"` on both targets, and `Change` is a stop after it

#### Scenario: A picture named over a link

- **WHEN** a merge holds a `Semantics` whose `Label` is `Acme` around a `Link`, and `Text("Open")`
- **THEN** both readings are `Group "Acme Open"`

#### Scenario: A dialog written inside a merge

- **WHEN** a merge holds `Text("Backup")` and an open `Overlay` labelled `Copy` around `Text("Copying")`
- **THEN** both readings are `Group "Backup"`, and then the dialog `Copy` and its text

#### Scenario: A component in a part draws again

- **WHEN** a component inside a dialog's `LabelPart(MergeSemantics(…))` draws other words in the browser
- **THEN** the dialog is named by the new words
