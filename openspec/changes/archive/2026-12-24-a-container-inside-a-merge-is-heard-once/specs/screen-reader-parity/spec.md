## MODIFIED Requirements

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

## ADDED Requirements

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
