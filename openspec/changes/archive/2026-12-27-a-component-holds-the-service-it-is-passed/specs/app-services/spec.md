## ADDED Requirements

### Requirement: A component holds the service its caller hands it

A component that takes a service through its constructor SHALL hold, on every target, what its caller handed it: an object, whether or
not the app registers a class for the interface, or `null`, whether the call writes it, leaves it to the parameter's default, or finds
it when it runs. The same SHALL hold for what a component hands its base, through `: base(…)`, through a primary constructor's base
clause, and where it writes no call. The browser's container SHALL answer only where nobody hands the constructor one: a page the
router builds, and a component built by the factory the SDK generates. A layout the app names SHALL be built around the page as the
constructor `UseLayout` takes says, whatever its twin's constructor takes first. A component with several constructors has one twin, its
widest's, so a service a narrower constructor hands on by `: this(…)` is still the container's there (#2897).

A component that cannot work without a service, one its parameter does not say may be null, SHALL still fail the build with EQ2116 where
the browser cannot build that service, whether or not every caller hands it one.

#### Scenario: A service of the caller's own

- **WHEN** an app registers `AddSingleton<IMark, Stars>()` and a page draws `new Row(new Dots(), "a")` over `Row(IMark? mark, string text)`
- **THEN** the row draws with `Dots` on the server and in the browser

#### Scenario: One handed null

- **WHEN** the same app draws `new Row(null, "a")`, or passes a value that is null when the page runs
- **THEN** the row draws without a mark on the server and in the browser

#### Scenario: One left out

- **WHEN** the same app draws `new Mixed("a")` over `Mixed(string text, IMark? mark = null)`
- **THEN** it draws without a mark on the server and in the browser

#### Scenario: A base handed null

- **WHEN** a component is declared `HandsNull() : Titled("t", null)` over `Titled(string title, IMark? mark = null)`, or writes no base
  call over a base whose service has a default
- **THEN** the base holds no mark on the server and in the browser

#### Scenario: A component with nothing of its own

- **WHEN** a component declares members to set and no constructor, over a base every parameter of whose constructor has a default, and a
  page draws `new Leaf { Tone = "w" }`
- **THEN** the leaf holds the tone and its base what its constructor's defaults say, on the server and in the browser

#### Scenario: A layout with a wider constructor

- **WHEN** an app writes `UseLayout<Frame>()` over a `Frame` that declares `Frame(VisualNode page)` and `Frame(IMark? mark, VisualNode page)`
- **THEN** the browser draws the page inside the frame, with no mark, as the server does

#### Scenario: A required service nobody registers

- **WHEN** a component takes `IMark mark`, nothing registers `IMark`, and the one page that draws it writes `new Row(new Dots(), "a")`
- **THEN** the build fails with EQ2116 at the component, which says what to write

#### Scenario: A page the router builds

- **WHEN** a page takes `IMark mark` and the app registers `Stars`
- **THEN** the browser's router builds it with `Stars`, as the server's container does

#### Scenario: A component of a type parameter

- **WHEN** a page draws `new Cell<IMark>(new Dots())` over `Cell<T>(T item)`
- **THEN** the cell holds the `Dots` it was handed
