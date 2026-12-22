## ADDED Requirements

### Requirement: A static delegate called by its bare name is called on the type that declares it

A call of a delegate held in a static field or property, written by its bare name, SHALL be a call of that static on
the type that declares it, wherever C# lets the bare name reach it: an instance method, a lambda, a derived class, and a
class that names it by `using static`. A delegate held on the instance SHALL be called on the instance, and one in a
local or a parameter by its own name. A static event's bare name SHALL be read, raised and subscribed to on the type that
declares it, in the same places.

#### Scenario: A static field called from an instance method

- **WHEN** `class Tool { static Func<int, int> Twice = n => n * 2; public int Go(int n) => Twice(n); }`
- **THEN** `new Tool().Go(3)` answers 6, as in .NET, where the call was `this.twice(n)` and threw

#### Scenario: A static property reached by using static

- **WHEN** a class under `using static Shelf.Store.Cased` calls `Twice(4)`, a `Func<int, int>` property of `Cased`
- **THEN** it answers 8, as in .NET

#### Scenario: A static event raised from an instance method

- **WHEN** `class Bell { public static event Action<int>? Rang; public void Ring(int n) => Rang?.Invoke(n); }`, and code
  subscribes through `Bell.Rang += h`
- **THEN** `new Bell().Ring(3)` calls `h`, as in .NET, where the event was read off the instance and nothing heard it
