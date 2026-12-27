## ADDED Requirements

### Requirement: A cast to a reference type refuses a value of another one

An explicit reference conversion the bound tree shows SHALL refuse, with .NET's InvalidCastException and at the point C# runs
it, a value `x is T` says is not of the target type, and SHALL let null through. It SHALL hold for a cast expression, for the
element of a `foreach` that names its type, and for each element of `Cast<T>()` as the sequence is walked. The operand SHALL be evaluated once, before the check. A value the browser cannot tell apart SHALL pass:
one asked to be a type `x is T` has no answer for, and an object with no class of its own. An implicit reference conversion
SHALL write nothing. The twins the runtime carries SHALL write no check.

#### Scenario: A value that is no string

- **WHEN** browser-side code runs `(string)o` over `object o = 2.50m`, inside a `try` that catches the InvalidCastException
- **THEN** it catches `Unable to cast object of type 'System.Decimal' to type 'System.String'.`, as in .NET; the twin handed
  the decimal on

#### Scenario: A class to its heir

- **WHEN** browser-side code runs `(Dog)animal` over a `Dog`, over a class that derives from it, over a `Cat` and over null
- **THEN** the first two give the value, the third throws an InvalidCastException and the fourth gives null, as in .NET

#### Scenario: A loop that names its items' type

- **WHEN** browser-side code runs `foreach (Dog dog in animals)`, or walks `animals.Cast<Dog>()`, over two dogs and a cat
- **THEN** the body runs for the two dogs, and the cat throws an InvalidCastException, as in .NET

#### Scenario: A member written through a cast that fails

- **WHEN** browser-side code runs `((Dog)animal).Tag = "blue"` over a `Cat`
- **THEN** the cast throws and nothing is written, as in .NET; the twin gave the cat a tag

#### Scenario: What the server wrote as an object

- **WHEN** a value a Server Action answered as `object` is cast to a class of the app's
- **THEN** it passes: it arrives as its members alone, which say no class
