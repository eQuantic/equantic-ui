# Delta

## ADDED Requirements

### Requirement: A page a test changes keeps what it loaded

After `PumpPageAsync`, a frame that builds a component anew SHALL draw it with what the page loaded, as the browser does
(`hydration-contract`, "What the server loaded stays with its component"). The element that holds a component's data
SHALL put it on every fresh instance built there, wherever the element's key moves it, while the component is handed what
it was handed when it loaded. A fresh instance handed anything else SHALL take the data loaded for a component of its type
handed the same key and arguments, where the page loaded one, and otherwise SHALL keep what its element holds, with the
arguments its parent hands it. An element that holds none SHALL draw the component's defaults, since nothing loads again.

What a component is handed SHALL be its captured parameters, the members other code can set, and each private field a
constructor of its type may have filled. A delegate and a service a constructor takes SHALL be left out. A private field
of a type whose constructors take nothing, one that holds a time or a `Guid` none of them takes, and one that holds an
object only its instance tells and none of them takes, SHALL be the component's own, and so SHALL a member other code can
set that starts from a time and that the prefetch assigned. Two values SHALL be the same when they hold the same, whatever
handlers are inside them, and one with nothing to compare SHALL be told by its instance.

What a component makes for itself and its prefetch does not write, a focus node or a controller, SHALL stay with the
instance that made it. A component with state SHALL keep its instance, and a new instance of one SHALL take what was
loaded for it once. Another `PumpPageAsync` SHALL load its page anew and keep nothing of the page before.

#### Scenario: A page that counts, over a component that loads

- **WHEN** a page with a counter holds a stateless component whose prefetch loads `Title stats`, and the test taps the
  counter and pumps
- **THEN** the frame reads `Tapped 1` and `Title stats`, where it read the component's default `loading`

#### Scenario: A list whose rows loaded changes

- **WHEN** a page loaded `acme=10` and `beta=20`, and taps reverse the rows, remove `acme` and bring it back, with a `Key`
  on the rows or without one
- **THEN** each frame shows every row with the price loaded for its own symbol

#### Scenario: A row nothing was loaded for

- **WHEN** a tap adds a row the page never loaded, with a `Key` of its own
- **THEN** it reads `new=0`, and the rows beside it keep their prices

#### Scenario: An argument changes

- **WHEN** a tap marks another row as chosen, an argument of the same component
- **THEN** both rows show the mark their page hands them, and each keeps its price

#### Scenario: A member starts from the time of the build

- **WHEN** a component's private field and a property other code can set start from the clock, its prefetch sets both, and
  the page builds again
- **THEN** both read what was loaded

#### Scenario: Another page

- **WHEN** a test calls `PumpPageAsync` again with another page of the same components
- **THEN** each one loads again, over nothing of the first page
