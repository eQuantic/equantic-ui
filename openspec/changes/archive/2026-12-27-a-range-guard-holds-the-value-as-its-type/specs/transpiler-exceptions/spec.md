## ADDED Requirements

### Requirement: What a range guard refuses is held as an object

The value a range guard of `ArgumentOutOfRangeException` refuses SHALL be held in `ActualValue` as the `object` .NET boxes it to
inside the guard: a `float`, and a nullable one's value, with its type, so its text has a `float`'s digits, a type test answers
for a `float` and a cast gives one back; an enum's member with its type and its name; and a list or an array compared by
reference. A null SHALL stay null. The exception's message SHALL be what it is without it.

#### Scenario: A float

- **WHEN** `ArgumentOutOfRangeException.ThrowIfNegative(-0.1f, "v")` runs and the exception is caught as `e`
- **THEN** `e.ActualValue` is written `-0.1` and `e.ActualValue is float` is true, as in .NET, where they were
  `-0.10000000149011612` and false

#### Scenario: An enum's member

- **WHEN** `ArgumentOutOfRangeException.ThrowIfEqual(Tone.Warm, Tone.Warm, "v")` runs and the exception is caught as `e`
- **THEN** `e.ActualValue` is written `Warm` and equals `Tone.Warm`, as in .NET

#### Scenario: A nullable that is null

- **WHEN** `ThrowIfEqual(n, null, "v")` runs over a `float? n` that is null
- **THEN** `ActualValue` is null, as in .NET
