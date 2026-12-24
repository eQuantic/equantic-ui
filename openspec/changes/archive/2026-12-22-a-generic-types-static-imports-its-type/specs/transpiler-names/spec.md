# transpiler-names

## MODIFIED Requirements

### Requirement: A type reached through its namespace is imported by what it binds

A type the C# reaches through its namespace, part of it, the whole of it or `global::`, through a
using alias, or by its name with its type arguments, SHALL be written by its twin's name and imported by the
symbol the model binds, as a type reached through a using is, whatever member the expression reads from it and
whatever the module holds: a component, a class, a record, a struct or a static class's function. Where no model
binds the name, a file compiled alone, a name with its type arguments SHALL be imported by the name it writes, as a
plain name is. An enum or an interface
reached that way SHALL import no module.

#### Scenario: A type reached through part of its namespace

- **WHEN** inside `namespace App.Chat`, `Portal.Fold.Text(2)`, `Portal.Fold.Max`, `new Portal.Tally().N` and `Portal.Tally.Zero` name the types of `App.Portal`
- **THEN** the module imports `Fold` and `Tally`, and each answers what .NET answers

#### Scenario: A type reached through its whole namespace, and through global::

- **WHEN** `App.Portal.Fold.Text(1)` and `global::App.Portal.Tally.Zero`
- **THEN** the module imports `Fold` and `Tally`, and each answers what .NET answers

#### Scenario: A type reached through a using alias

- **WHEN** `using F = App.Portal.Fold;` and `F.Text(4)`, `F.Max`, and `using Counter = App.Portal.Tally;` and `new Counter().N`
- **THEN** the module writes and imports `Fold` and `Tally`, and each answers what .NET answers

#### Scenario: An enum's member reached through its namespace

- **WHEN** `Portal.Mood.Loud` and `App.Portal.Mood.Calm`
- **THEN** each is its member's value, and the module imports no module of the enum's name

#### Scenario: A vocabulary type the runtime ships no twin for

- **WHEN** `CurveEvaluator`, which is `[ServerOnly]`, is named bare, through its namespace or through a using alias
- **THEN** the build fails with EQ2010 where it is written, and no module imports its name

#### Scenario: A static member of a generic type

- **WHEN** a class reads `Cache<string>.Hold(5)`, `Cache<string>.Hits` or `Cache<string>.Name` of `App.Store.Cache<T>`, the app's or a referenced project's, and names the type nowhere else
- **THEN** its module imports `Cache`, and each answers what .NET answers, where the module imported nothing and the read threw

#### Scenario: A generic type reached by each other spelling

- **WHEN** `App.Store.Cache<string>.Hold(6)`, `Store.Cache<string>.Hold(7)`, `global::App.Store.Cache<string>.Hold(8)`, and `Kept.Hold(9)` under `using Kept = App.Store.Cache<string>;`
- **THEN** each module imports `Cache`, and each answers what .NET answers

#### Scenario: A generic type whose twin has another name

- **WHEN** `Math<int>.Twice(4)` of the app's `Math<T>`, and `Kept<int>.Tag(3)` of a `Kept<T>` declared inside `Owner`, written in `Owner`'s own code or under `using static` of it
- **THEN** each is written and imported by its twin's name, `Math$` and `Owner$Kept`

#### Scenario: A static generic class

- **WHEN** `Table<int>.Add(2)` of a static `Table<T>`, by its name, its namespace or an alias
- **THEN** the module imports `Table` and calls the closed type's statics, as #1855 keeps them
