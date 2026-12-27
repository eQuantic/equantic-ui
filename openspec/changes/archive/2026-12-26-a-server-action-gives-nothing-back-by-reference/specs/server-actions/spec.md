## ADDED Requirements

### Requirement: A Server Action gives nothing back by reference

An answer carries the action's result alone, so a Server Action with a `ref` or an `out` parameter SHALL fail the build with EQ2022, at
the parameter, naming the component, the action and the parameter, and saying to answer a value that holds both. One error SHALL be
reported for each such parameter. An action that answers by reference (`ref` or `ref readonly`) SHALL fail the same way, at its return
type. A component declared inside another SHALL be charged with its own actions, and the outer one with none of them. An `in` or a `ref readonly` parameter, which the action only reads, SHALL build and SHALL be sent as
its value, a `CancellationToken` being the request's as it is by value. A `[ServerOnly]` method SHALL keep every shape C# has.

#### Scenario: An out parameter

- **WHEN** a component declares `[ServerAction] public Task<bool> TryFind(string word, out string label)`
- **THEN** the build fails with EQ2022 at `out string label`

#### Scenario: A token by reference

- **WHEN** an action declares `ref CancellationToken stop`
- **THEN** the build fails with EQ2022 at that parameter, where the stub kept the token in the browser and the server refused the call

#### Scenario: A result by reference

- **WHEN** an action declares `public ref int Count()`
- **THEN** the build fails with EQ2022 at `ref int`

#### Scenario: An action of a component inside another

- **WHEN** a component declares a nested component whose action takes `out string label`
- **THEN** the error names the nested component, and the outer one builds with its own actions

#### Scenario: A parameter that is only read

- **WHEN** an action declares `in int count`, or `ref readonly int count`
- **THEN** it builds, and its stub sends the count

#### Scenario: A method that stays on the server

- **WHEN** a `[ServerOnly]` method of the component declares `out string label`
- **THEN** it builds, and nothing of it crosses
