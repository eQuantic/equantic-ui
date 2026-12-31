# transpiler-expressions Delta Specification

## ADDED Requirements

### Requirement: A function written in a member is one delegate for its object and its place

A local function, a lambda and an anonymous method that capture no variable SHALL be the same delegate each time the member they are
written in runs: one for each object where they read the instance, and one for the app where they read nothing, so `-=` takes away what
an earlier run of the member added, and `==`, a record's equality and a set find the two equal. What a function calls through another
local function SHALL count as its own, a constant SHALL count as nothing, and a parameter of the type's own list SHALL count as the
instance where a member reads it. A function that captures a variable of the member SHALL be another delegate at each run, and one within
it. Two functions written at two places SHALL be two, whatever they are named and whatever they do.

A local function that is only called, or handed to a LINQ operator, and a lambda handed to code that runs it and tells it from no other,
SHALL be written with nothing around it. A lambda that is the right side of `+=`, or the argument of a .NET method or of one that only keeps it, MAY be a delegate of
its own at each run. In a generic class or method, a function that captures no variable MAY be one delegate for every type argument.

#### Scenario: A handler an earlier call added

- **WHEN** `void Toggle(bool on) { void Hear() => Count++; if (on) Rang += Hear; else Rang -= Hear; }` runs with true and with false, and the event is raised
- **THEN** the handler does not run, as in .NET, and the same holds for a static local function, a lambda and an anonymous method held in a variable

#### Scenario: A handler over a variable

- **WHEN** the handler above reads a parameter of `Toggle`, itself or through a local function it calls
- **THEN** the second call takes nothing away and the handler runs, as in .NET

#### Scenario: What a member answers

- **WHEN** a program evaluates `t.Given() == t.Given()` and `t.Given() == u.Given()` for `Action Given() => () => Count++;` and two objects
- **THEN** the answers are True and False, as in .NET

#### Scenario: A local function that is only called

- **WHEN** a method calls its local function and hands it to nothing, or writes `xs.Where(Fits)` with it
- **THEN** the module holds the function and its calls, and names no delegate
