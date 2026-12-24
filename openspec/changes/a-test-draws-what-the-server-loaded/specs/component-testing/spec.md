# Delta

## ADDED Requirements

### Requirement: A page a test changes keeps what it loaded

After `PumpPageAsync`, a frame that builds a component anew SHALL draw it with what the page loaded, as the browser does
(`hydration-contract`, "What the server loaded stays with its component"). The element that holds a component's data
SHALL put it on every fresh instance built there, wherever the element's key moves it, while the component is handed what
it was handed when it loaded. A fresh instance handed anything else SHALL take the data loaded for a component of its type
handed the same key and arguments, where the page loaded one, and otherwise SHALL keep what its element holds, with the
arguments its parent hands it. An element that holds none SHALL draw the component's defaults, since nothing loads again.

What a component is handed SHALL be what the build named in the hydration manifest (`hydration-contract`, "The manifest
names what a component's parent hands it"), read as the parent made the component, before its first build. A component
with state stays the first instance while its page loads, and SHALL count as handed what its parent handed it last. Two
values SHALL be the same when they hold the same, whatever handlers are inside them, and one with nothing to compare, or
that cannot be read, SHALL be told by its instance. Content SHALL be told by what it holds too, since a page makes it
anew on every build: a component in it by what it was handed, and a key or a controller in it by its instance. An
argument the server's code changed in place SHALL be the same argument both as it was and as that code left it.

For a component no manifest describes, one a test project declares, every member that would cross and every one a parent
can set SHALL count as handed, since nothing says where a value of it came from, and what its parent hands it SHALL win.
So SHALL every such member a base of another project declares, which no manifest describes either. An object only its
instance tells SHALL be the component's own there when no code outside can set it and no constructor takes it.

Each instance SHALL take a copy of what was loaded, and of what the pairs, the tuples and the collections in it hold,
those that never change included. What a component makes for itself and its prefetch does not write, a focus node or a
controller, SHALL stay with the instance that made it. A component with state SHALL keep its instance, and a new
instance of one SHALL take what was loaded for it once. The data SHALL be the tree's it was loaded for: a root of
another kind has none, and another `PumpPageAsync` SHALL load its page anew, over no instance and no data of the page
before.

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

#### Scenario: An argument its component keeps in another shape

- **WHEN** a page hands a title through a property that trims it into a private field, or a week as a number its
  constructor makes a date of, and a tap hands another title or another week
- **THEN** the frame shows the new title and the new date, beside what was loaded

#### Scenario: Content made anew

- **WHEN** a page hands two loaders a text, a component or a list of records with content in them, makes that content anew
  on each build, and taps reverse the loaders, close them and open one again
- **THEN** each frame shows beside every content what was loaded for it

#### Scenario: A panel handed what its page loads

- **WHEN** a page loads the title it hands a panel with state, which loads a count of its own, and taps close the panel
  and open it again
- **THEN** the panel reads `Sales: 42`, as it did when the page loaded

#### Scenario: A row over a base of another project

- **WHEN** a row that loads takes its symbol through a property a base of another project declares, and a tap reverses two
  of them, with no `Key`
- **THEN** each reads the price loaded for its own symbol

#### Scenario: A component of the test's own

- **WHEN** a test declares a component that loads, with an argument, and a tap hands it another one
- **THEN** the frame shows the new argument, beside what was loaded

#### Scenario: An instance writes into the list it loaded

- **WHEN** a handler adds an item to a list a stateless component loaded, and the component leaves the page and comes back
- **THEN** the new instance shows the list as it was loaded

#### Scenario: Another page

- **WHEN** a test calls `PumpPageAsync` again with another page of the same components
- **THEN** each one loads again, over nothing of the first page
