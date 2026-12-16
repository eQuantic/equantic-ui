## ADDED Requirements

### Requirement: A name read from content takes the name a part's author gave it

Where a control with no label of its own is named by what it holds, and where a `LabelPart` or a `DescriptionPart`
names or describes by the words it holds, a part its author named SHALL give that name and nothing it holds, on every
target, as a browser takes a child's `aria-label` or an image's `alt`: a `Semantics` or a `Group` with a label, and an
`Icon`, an `Image`, a `Vector` or a `Drawing` with one. What a reader passes over SHALL give nothing.

#### Scenario: A button that holds a labelled icon

- **WHEN** `Pressable(Icon(Icons.Close, label: "Close"))` with no label is read on Photon and through the web harness
- **THEN** both read a button named "Close"

#### Scenario: A button that holds a named part

- **WHEN** `Pressable(Semantics(Text("x")) { Label = "Close" })` with no label is read on both targets
- **THEN** both read a button named "Close", and the "x" the part hides is not in its name

#### Scenario: A dialog named by a part that holds a named part

- **WHEN** a modal `Overlay`'s `LabelPart` holds `Icon(Icons.Search, label: "Rename")` or
  `Semantics(Text("x")) { Label = "Rename" }`, and its `DescriptionPart` holds a part named "Letters only"
- **THEN** both targets read a dialog named "Rename" and described as "Letters only"

#### Scenario: Words beside a part a reader passes over

- **WHEN** `Pressable(Row[Text("Save"), ExcludeSemantics(Text("hidden"))])` with no label is read on both targets
- **THEN** both read a button named "Save"
