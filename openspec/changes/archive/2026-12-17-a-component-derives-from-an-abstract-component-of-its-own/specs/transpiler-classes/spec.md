## ADDED Requirements

### Requirement: A component may derive from an abstract component of its own

The build SHALL write a component that derives from an abstract component of the app's or the library's own as C# runs
it: the derived component's constructor SHALL hand its base's constructor the arguments of its `: base(…)`, and the
abstract component SHALL be an abstract class whose `Build`, when it declares none, stays abstract for the subclass to
implement.

#### Scenario: The base's constructor receives its arguments

- **WHEN** `NameBox : SheetView` declares `public NameBox(Controller controller) : base(controller)`
- **THEN** its twin's constructor hands `super` the controller, and the base holds it

#### Scenario: The base stays abstract

- **WHEN** `SheetView : StatefulComponent` is abstract and declares no `Build`
- **THEN** its twin is an abstract class with no `build` of its own, and `NameBox`'s twin implements it

#### Scenario: The runtime's views share it

- **WHEN** the spreadsheet's grid and bars derive from `SheetView`
- **THEN** the runtime's strict `tsc` accepts their twins
