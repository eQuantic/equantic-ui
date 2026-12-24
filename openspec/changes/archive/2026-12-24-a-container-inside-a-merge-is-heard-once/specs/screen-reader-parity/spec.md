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
