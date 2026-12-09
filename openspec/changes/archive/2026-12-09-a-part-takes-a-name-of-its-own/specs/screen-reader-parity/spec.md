## ADDED Requirements

### Requirement: A part named by its author is one picture on every target

A `Semantics` node whose `Label` is not empty SHALL be heard as ONE stop, an image named by its `Label`, with the
part's bounds, and nothing in its subtree SHALL be a stop of its own. On the web its host SHALL carry `role="img"` and
the label as its `aria-label`, in the server's lowering and in the browser's alike. With an empty `Label` the node SHALL
be read as if it were not there, with no role on its web host. It SHALL add no geometry of its own. Inside a
`MergeSemantics`, its label SHALL be one of the names the merged stop joins, on every target.

#### Scenario: A glyph and a decoration

- **WHEN** `Row[Semantics(Row[Icon(Mail), Box(8×8)]) { Label = "Home" }, Text("Shown")]` is read on Photon through
  `PhotonHost.Semantics()` and on the web through `ComponentTester`
- **THEN** both readings are `Image "Home"` and then `StaticText "Shown"`, the image wider than the glyph alone, and
  the web's markup names the part on a host with `role="img"`

#### Scenario: What the part draws is not heard besides its name

- **WHEN** `Semantics(Row[Text("★★★★☆"), Icon(Info, label: "More")]) { Label = "Four of five" }` is read on both targets
- **THEN** both readings are one stop, `Image "Four of five"`

#### Scenario: An empty label

- **WHEN** `Semantics(Row[Text("Draft")])` with no label is read on both targets
- **THEN** both readings are `StaticText "Draft"`, and the web's host carries no role

#### Scenario: Inside a merge

- **WHEN** `MergeSemantics(Row[Semantics(Row[Icon(Warning), Box(8×8)]) { Label = "Warning" }, Text("Disk almost
  full")])` is read on both targets
- **THEN** both readings are one stop, `Group "Warning Disk almost full"`
