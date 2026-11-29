## ADDED Requirements

### Requirement: A merged subtree can be one heading

A `MergeSemantics` node SHALL take `HeadingLevel`, 0 to 6, refused outside them where it is set; 0 is the merge as it
is today. With a level above 0 the merged stop SHALL be ONE heading of that level, named as every merged stop is named
(the joined names of what its subtree says, an image's label included), and never a control: a control inside it
SHALL stay a stop of its own, after the heading, and be no part of the heading's name. On Photon the stop SHALL be a
`StaticText` carrying the level, which every bridge reports as the platform's heading. On the web the merge's host
SHALL carry `role="heading"` and `aria-level`, named by the parts it hides, on the server and in the browser alike.
No `Text` inside SHALL be a heading of its own unless it names a level itself.

#### Scenario: Two texts are one heading

- **WHEN** `MergeSemantics(Row[Text("Acme"), Text("beta", TypeRole.Caption)]) { HeadingLevel = 1 }` is read on
  Photon through `PhotonHost.Semantics()` and on the web through `ComponentTester`
- **THEN** both readings are exactly one heading, `StaticText "Acme beta" (level 1)`, and the web has one element with
  `role="heading"` and `aria-level="1"` and no `h1`

#### Scenario: An image alone is a heading named by its label

- **WHEN** `MergeSemantics(Image(logo, label: "Acme")) { HeadingLevel = 1 }` is read on both targets
- **THEN** both readings are one level-1 heading named "Acme"

#### Scenario: A control inside a heading stays a control

- **WHEN** `MergeSemantics(Row[Text("Inbox"), IconButton(Icon(Icons.Close), "Close")]) { HeadingLevel = 2 }` is
  read on both targets
- **THEN** the readings are `StaticText "Inbox" (level 2)` and then `Button "Close"`, and pressing the button calls
  its handler

#### Scenario: A level outside the six is refused

- **WHEN** C# writes `new MergeSemantics(child) { HeadingLevel = 7 }`, or the twin is handed `headingLevel: 7`
- **THEN** both throw, naming the range 1 to 6
