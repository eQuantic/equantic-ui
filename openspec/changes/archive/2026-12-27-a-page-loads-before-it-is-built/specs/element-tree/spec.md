## MODIFIED Requirements

### Requirement: The server draws a write-once page through an owner for the request

The server SHALL draw a write-once page through a structural `MarkupHost` it keeps for the request,
each prefetch round a frame of that one tree, and a client navigation's discovery of it SHALL run
the same rounds through the same kind of host. A component that loads data SHALL NOT be built before it has
loaded: a frame that reaches one SHALL name it at its position and draw nothing there. After a frame,
`ServerDataRounds` SHALL ask each component that loads data, that the frame reached and that was not asked,
one at a time and in the order the frame named them, and SHALL have their positions, and only those, build in the
next frame, with the instance that loaded. So a component that loads SHALL be built once, from its data, and one the
tree leaves out SHALL be neither asked nor built. A round is a frame that reached a component to ask, and a bound of ten
SHALL stop before the tenth asks: what still waits SHALL then be built with its defaults, in one more frame, its
markup and payload agreeing. The markup SHALL be byte for byte what drawing the tree with its data from the start
writes, and the hydration payload SHALL name each component by its
position (`r{tree}/{type}@{slots}`) and carry every component that loads data or holds a value from the
container, read off the instances that drew, or off those of a navigation's last round, which draws nothing. An escape-hatch page SHALL draw each write-once bridge
through a structural host of its own, drawn once, putting back before a fresh instance builds what an
earlier round loaded at its position, and leaving one that loads data unbuilt until there is something to put back.

#### Scenario: A round draws the instance that loaded

- **WHEN** a page composes a stateless component that loads, and draws whether the instance drawing it
  is the one whose prefetch ran
- **THEN** the markup says it is

#### Scenario: What a round could not put back

- **WHEN** a component's prefetch stores a delegate, and what it builds depends on that delegate and
  loads data of its own
- **THEN** a full load draws what it composed with its data, and a navigation's payload carries it

#### Scenario: A chain deeper than the bound

- **WHEN** each component of a chain exists only once the one above it has loaded, twelve deep
- **THEN** the page is drawn with nine links loaded and the tenth at its defaults, and the payload says the same of each

#### Scenario: A page that keeps a node built from its data

- **WHEN** a page loads a file and keeps the editor it builds from it, `_editor ??= new CodeEditor(_text)`, and a browser asks for the
  page
- **THEN** the served HTML shows the file, and the page hydrates with it

#### Scenario: A page that loads is built once

- **WHEN** a page that loads its own data is requested, or a navigation asks for its data
- **THEN** its prefetch runs first and it is built once

#### Scenario: A layout that loads

- **WHEN** the app's layout loads data too, and keeps a node it builds from it
- **THEN** the layout is asked and built, then the page is, each built once, and both travel

#### Scenario: A page its layout leaves out

- **WHEN** the app's layout draws a sign-in form in place of a page that loads data and says its title, its description and its status
  from it
- **THEN** the page is neither asked nor built, and the title, the description and the status are the ones it says with nothing loaded

#### Scenario: A component the page composes

- **WHEN** a page loads how many cards it composes, and each card loads its title and keeps the text it builds from it
- **THEN** each card is asked after the frame that reached it, and is built once, from its title

#### Scenario: A component in any holder

- **WHEN** a component that loads stands in any node of the vocabulary that takes a node
- **THEN** the page the rounds end with is the one drawn with its data from the start

#### Scenario: A component an animated builder answers

- **WHEN** an `AnimatedBuilder` answers a new stateless component that loads, each time it is asked
- **THEN** the builder is asked once while the rounds run, the component is asked once, and the page draws it with its data

#### Scenario: A stateful section handed what its page loads

- **WHEN** a page whose prefetch loads `675617` builds a stateful section that loads nothing, handing it
  the loaded value through its constructor, and the server renders the page
- **THEN** the served HTML shows `Section: 675617`, not the page's default

#### Scenario: A stateful loader under a page that loads

- **WHEN** a page that loads composes a stateful component that loads too
- **THEN** each is asked once, and the component draws what it loaded

## REMOVED Requirements

### Requirement: While the server loads a page's data, only what loads keeps its instance

**Reason**: a component that loads is built once, from its data, so no build of the rounds hands a position a fresh instance.

**Migration**: `BuildOwner.KeepsInstance` is gone. A position keeps its stateful instance, as in every other tree.
