# hydration-contract

## ADDED Requirements

### Requirement: A record held as the one it derives from is refused where the browser asks which it is

A member declared as a record of the app's own that others derive from, or a value that holds one, SHALL be read by the rule of
a class others derive from: a prefetch that gives it a value whose record the work does not say, and a Server Action that
answers with one, SHALL fail the build with EQ2021 where what the browser runs depends on which record it is. That is a member
one below overrides, a test, a cast, a loop or an `OfType` that names one, `GetType()`, and what C# writes for each record: its
text, and its equality, through `==`, `!=`, `Equals` or a call that compares the items, those of a record or a tuple that holds
it among them. A test for null, a call that compares a
key of the items or is handed the comparison itself, and a member no record below overrides SHALL NOT refuse it.

#### Scenario: A circle held as a shape

- **WHEN** a prefetch adds a `Circle` to a `List<Shape>`, both records, and `Build` shows `shape.Area()`, which `Circle` overrides
- **THEN** the build fails with EQ2021, since nothing sent says which `Shape` it is

#### Scenario: What the base answers alone

- **WHEN** the same page shows `shape.Name` and orders the list by it
- **THEN** it builds

#### Scenario: Two records compared

- **WHEN** the same page compares two of the shapes with `==`
- **THEN** the build fails with EQ2021, since C# writes the equality of each record

#### Scenario: A record no other derives from

- **WHEN** a prefetch fills a `List<Note>` and no record derives from `Note`
- **THEN** it builds, whatever the page asks of a note
