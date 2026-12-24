# transpiler-names

## ADDED Requirements

### Requirement: A type parameter is no type to import

A module SHALL import nothing for a type parameter, a method's, a local function's or its class's own, wherever a
declaration states it: a local, a parameter, a property, a lambda, a pattern, an array, a nullable, a tuple or a type
argument. What a name is SHALL be asked of the model, in a file compiled alone too, and not read from the name: beside a
type parameter that has the name of a type of the app, a member that means that type SHALL import it.

#### Scenario: A component's generic method

- **WHEN** a component's `Copy<T>(List<T> items)` holds `List<T> next = [.. items];`
- **THEN** its module imports nothing named `T`, in TypeScript and in plain JavaScript, compiled in a build or alone

#### Scenario: A parameter named as a type of the app

- **WHEN** a component's `Many<Item>(Item one)` holds `List<Item> all = [one, one];`, and the app has a class `Item` the component names nowhere else
- **THEN** its module does not import `Item`

#### Scenario: The type itself, beside a parameter of its name

- **WHEN** the same component's `Made()` holds `Item one = new();`
- **THEN** its module imports `Item`, and `Made()` answers what .NET answers
