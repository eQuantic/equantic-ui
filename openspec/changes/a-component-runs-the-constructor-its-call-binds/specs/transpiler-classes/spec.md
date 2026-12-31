## ADDED Requirements

### Requirement: A component runs the constructor its call binds

The twin of a component that declares several constructors SHALL run, for each call, the one C# binds, wherever the call is written: a `new`, a
target-typed one, an element of a collection, a `: base(…)` or a `: this(…)`, implied ones included. It SHALL start the component's members, run the
base's constructor and its body in C#'s order, and the caller's object initializer SHALL be applied after them. A component with one constructor SHALL be
written as if this requirement were not here.

#### Scenario: The narrow one and the widest

- **WHEN** a component declares `Card() { Say += "none"; }` and `Card(string text) { Say += text; }`, and a page builds `new Card()` and `new Card("x")`
- **THEN** the first says `none` and the second `x`, as in .NET

#### Scenario: Two that take as many

- **WHEN** a component declares one constructor over a `string` and one over an `int`
- **THEN** each call runs its own, as in .NET

### Requirement: A captured parameter is apart from every member

A primary constructor's parameter that a member of a class, a struct or a component reads SHALL be held in a slot named after it and the type that
captures it, on the server's hydration as in the twin, so that no member of its name shares it: the type's own, a base's, or one a type derived from it
declares, in a referenced project included.

#### Scenario: A property below the type that captures it

- **WHEN** `class A(int n) { public int Get() => n; }` and `class C() : A(1) { public int N { get; set; } = 7; }`
- **THEN** `new C().Get()` is 1 and `N` is 7, as in .NET
