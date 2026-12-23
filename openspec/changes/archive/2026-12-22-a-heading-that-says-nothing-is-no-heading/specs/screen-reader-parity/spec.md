## MODIFIED Requirements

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

- **WHEN** `AppBar(Semantics(Link("/", Image(logo))) { Label = "Acme" })`, or the same with a `Group`, is read on both
  targets
- **THEN** both readings start with `StaticText "Acme" (level 1)`, and the web does not hide the part

#### Scenario: A named group with no control in it

- **WHEN** `AppBar(Group(Image(logo)) { Label = "Acme" })` is read on both targets
- **THEN** both readings are `StaticText "Acme" (level 1)` alone

#### Scenario: A picture named with spaces

- **WHEN** a heading merge holds `Image(logo, label: "  ")` alone
- **THEN** neither target reads a heading or a picture

#### Scenario: What an inner merge took

- **WHEN** a heading merge holds a merge with no level around `Text("", spans: ["Welcome to ", link "Acme"])`
- **THEN** both targets read the link and no heading, and the web names the link "Welcome to Acme"
- **AND** a merge with no level around a named group over a button gives the heading around it no name either
- **AND** a merge with no level around `Semantics(Link("/", Image(logo))) { Label = "Acme" }` leaves the heading around it
  named "Acme"

#### Scenario: A level outside the six is refused

- **WHEN** C# writes `MergeSemantics(child, headingLevel: 7)` or `headingLevel: 0`, or the twin is handed either
- **THEN** both throw, naming the range 1 to 6
