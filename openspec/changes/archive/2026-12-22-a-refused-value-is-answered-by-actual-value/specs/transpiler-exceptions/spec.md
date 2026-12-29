# Delta

## ADDED Requirements

### Requirement: A value the runtime refuses is answered by ActualValue

Where .NET states the actual value in an `ArgumentOutOfRangeException` a framework call throws, the exception the runtime
throws in its place SHALL answer that value from `ActualValue` and SHALL end its message with it, written as the current
culture writes it. Where .NET states none, `ActualValue` SHALL be null and the message SHALL NOT name one. One module of
the runtime SHALL write the actual value into a message, from the value the exception holds. A `float` SHALL be held
with its type. An `int` that is zero SHALL be taken wherever .NET takes a zero, however the browser computed it, and
SHALL be answered as `0` where it is refused.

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

#### Scenario: A float that is not exact in binary

- **WHEN** `new BoxConstraints(-0.1f)` runs, the exception is caught and `$"{e.ActualValue}"` is written
- **THEN** it is `-0.1`, as the message states and as in .NET, where the bare number wrote `-0.10000000149011612`

#### Scenario: A zero that is a quotient

- **WHEN** `int a = 3, b = 4; new StringBuilder("abc").Remove((a - b) / 2, 1)` runs
- **THEN** it removes the first character, as in .NET, though JavaScript answers `-0` for the quotient

#### Scenario: A refused zero that is a quotient

- **WHEN** `int a = -1; new HashSet<int> { 1, 2 }.TrimExcess(a / 2)` runs, the exception is caught and
  `$"{e.ActualValue}"` is written
- **THEN** it is `0`, as the message states and as in .NET, where the quotient itself wrote `-0`
