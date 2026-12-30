## MODIFIED Requirements

### Requirement: An exception carries its .NET type

A .NET exception in the browser SHALL carry the .NET types it is, the most derived first and
`System.Exception` last. `new T(…)` for an exception type, decided by T's symbol whatever its name and
including an app's own class and the target-typed `new(…)`, SHALL build one with T's chain, and an
exception the runtime throws on .NET's behalf SHALL be of the type .NET throws for the same operation.
A JavaScript `TypeError` SHALL read as a `NullReferenceException`, and any other error without a chain
as an `Exception` and nothing more specific. A `throw` of a null SHALL throw a `NullReferenceException`, whatever a `!` says of
it. A type pattern, a switch arm and an `as` over an exception
type SHALL test that type.

#### Scenario: A type pattern over exceptions

- **WHEN** `Exception e = new ArgumentNullException("p"); return $"{e is ArgumentException}{e is InvalidOperationException}{e is Exception}";` runs
- **THEN** it answers `TrueFalseTrue`, as .NET does

#### Scenario: An overflow the runtime throws

- **WHEN** `int m = int.MaxValue; try { return checked(m + 1); } catch (DivideByZeroException) { return 1; } catch (ArithmeticException) { return 2; }` runs
- **THEN** it answers 2, as .NET does

#### Scenario: A null that is thrown

- **WHEN** `try { Exception? x = null; throw x!; } catch (InvalidOperationException) { return 1; } catch (NullReferenceException) { return 2; }` runs in an
  app, where nullable is on
- **THEN** it answers 2, as .NET does, where the null went out as it was and no clause took it

#### Scenario: A member read through null

- **WHEN** `string s = null; try { return s.Length; } catch (ArgumentException) { return 1; } catch (NullReferenceException) { return 2; }` runs
- **THEN** it answers 2, as .NET does

#### Scenario: A null argument a .NET method refuses by name

- **WHEN** `DateTime.Parse(null!)`, `string.Format(format, 1)` with a null `format`, or
  `new string((char[])null!, 0, 0)` runs inside `try` with clauses for `NullReferenceException` and
  `ArgumentNullException`
- **THEN** the `ArgumentNullException` clause takes it, its message naming the parameter as .NET's
  does, where reading the argument through null threw a NullReferenceException

#### Scenario: An exception class of the app's own

- **WHEN** `class GateClosedException : InvalidOperationException` is thrown and caught by
  `catch (ArgumentException) { … } catch (GateClosedException e) { return e.Message; }`
- **THEN** the second clause takes it and answers its message, as .NET does
