## ADDED Requirements

### Requirement: A component's initializers run as C# runs them

A component's fields and auto-properties SHALL start as a plain class's do: a primary constructor's parameters SHALL
have the values they were given before any initializer runs, the initializers SHALL run in the order they are written,
a field's and a property's alike, and a component that derives from one of the app's or a library's own SHALL run them
before its base's constructor and before the arguments it hands it. An auto-property that overrides one its base starts
SHALL hold its own start. A parameter SHALL be held on the instance only where a member reads it, and what an
initializer steps SHALL be what the members read; a lambda an initializer makes SHALL read what a method wrote. The
class SHALL start a member itself wherever none of this can be told, so a component of constants alone pays no
constructor for it.

#### Scenario: A field that reads a member of a parameter

- **WHEN** `class Greeting(Person person) : StatefulComponent` declares `private string _name = person.Name;`
- **THEN** `new Greeting(new Person("Ana"))` holds `Ana` in the browser, as the server drew it, where it threw

#### Scenario: A field that reads the parameter itself

- **WHEN** `class Plain(string name) : StatelessComponent` declares `private readonly string _name = name;`
- **THEN** `_name` is what `name` was given, where it was undefined, and the instance holds no `name`

#### Scenario: A parameter each initializer steps

- **WHEN** `class Counted(int count) : StatefulComponent` declares `private int _first = count++;`,
  `public int Second { get; } = count++;` and `private int _third = count;`, and a property reads `count`
- **THEN** `new Counted(4)` holds 4, 5 and 6, and reads 6 for `count`, as in .NET

#### Scenario: Fields and properties in the order they are written

- **WHEN** a component declares a property, a field and a property, each logging as it starts
- **THEN** the three log in that order, as in .NET, where the fields all logged first

#### Scenario: Over a base of the app's own

- **WHEN** `class Card(int width) : Framed(width)` declares a field whose initializer logs, and `Framed`'s constructor logs
- **THEN** the field logs first, as in .NET
