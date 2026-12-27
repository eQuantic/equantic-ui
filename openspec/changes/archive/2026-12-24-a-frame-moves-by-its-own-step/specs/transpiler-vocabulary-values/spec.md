## ADDED Requirements

### Requirement: A value the browser measures reaches C# as .NET holds it

Where C# declares a `float`, or a value of the vocabulary with a `float` inside it, what the runtime hands C# code SHALL
be the nearest single to what the browser measured. It holds for what a node's callback takes, for what an interface of the
vocabulary hands whoever subscribes to it, and for what the runtime tells a model of the shared library.

#### Scenario: A frame's delta

- **WHEN** a component subscribed to `IFrameTicker` hears two frames whose times are 0.1 ms apart
- **THEN** the second tick's `DeltaMs` is `0.1f`

#### Scenario: A pointer over the code

- **WHEN** a mouse rests on a code editor and presses it at a point 0.1 px from its corner on each axis
- **THEN** the editor's model is told of a hover and of a press at `new Point(0.1f, 0.1f)`

#### Scenario: A finger that pans a table

- **WHEN** a finger pans a table from a point 0.1 px from its corner
- **THEN** each place the table's scroll is told of is a `Point` of singles
