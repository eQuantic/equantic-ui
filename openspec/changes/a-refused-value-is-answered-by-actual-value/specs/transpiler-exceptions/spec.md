# Delta

## ADDED Requirements

### Requirement: A value the runtime refuses is answered by ActualValue

Where .NET states the actual value in an `ArgumentOutOfRangeException` a framework call throws, the exception the runtime
throws in its place SHALL answer that value from `ActualValue` and SHALL end its message with it, written as the current
culture writes it. Where .NET states none, `ActualValue` SHALL be null and the message SHALL NOT name one. One module of
the runtime SHALL write the actual value into a message, from the value the exception holds.

#### Scenario: A sorted set copied from a negative index

- **WHEN** `new SortedSet<int> { 1 }.CopyTo(new int[1], -1)` runs and the exception is caught
- **THEN** its `ParamName` is `index`, its `ActualValue` is -1 and its message ends with "Actual value was -1.", as in
  .NET, where `ActualValue` was null

#### Scenario: Text joined from past its end

- **WHEN** `string.Join(",", new[] { "a", "b" }, 2, 1)` runs and the exception is caught
- **THEN** its `ParamName` is `startIndex` and its `ActualValue` is 2, as in .NET

#### Scenario: A call .NET states no value for

- **WHEN** `new List<int>(-1)` runs and the exception is caught
- **THEN** its `ActualValue` is null and its message names no actual value, as in .NET

#### Scenario: In a culture with its own minus sign

- **WHEN** a `BoxConstraints` is built with a minimum of -1.5 in sv-SE
- **THEN** the message ends with the value as sv-SE writes it, its minus sign and its decimal comma included
