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
