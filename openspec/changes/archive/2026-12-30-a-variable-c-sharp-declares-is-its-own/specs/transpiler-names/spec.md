## ADDED Requirements

### Requirement: A variable and a type of one name are two

A variable C# declares, a local, a parameter, a pattern's, a loop's, a query's or a `catch`'s, SHALL be written under a name no type's twin
has. One whose name starts with a capital SHALL take a `$` after it, at its declaration and at every reference, and so SHALL a class, a
record, a struct, an interface, an enum or a static class no other type declares, whose name does not start with one: its twin, its module
and every import of it, the server's name for a page's module included. A type parameter SHALL keep its name. No name eqc makes, a local
function's it renames or a parameter's that nothing reads, SHALL be one a type is written as.

#### Scenario: A local named like a nested type

- **WHEN** `int Bag = 5; return One.Bag.Held + Bag;` runs over a `Held` of 60
- **THEN** it answers 65, as in .NET, where the browser read the number's `Held`

#### Scenario: A static the class inherits, named by nothing

- **WHEN** `Sack : Bag` runs `int Bag = 1; return Held + Bag;`
- **THEN** it answers 1 more than `Bag.Held`, as in .NET

#### Scenario: A pattern that names its variable as its type

- **WHEN** `o is Shape Shape ? Shape.N + Circle.Made : 0` runs over a `Circle`
- **THEN** it answers what .NET answers, where the browser threw

#### Scenario: A class in lower case

- **WHEN** `var item = new item(); return item.N + global::item.Made;` runs
- **THEN** it answers what .NET answers, where the browser threw, and the module of the class is `item$`

#### Scenario: A local function renamed beside a class in lower case

- **WHEN** a method holds a local `item` in one block, `global::item.Made` in another, and a local function `Item()`
- **THEN** each answers what .NET answers: the function is `item$2`, and `item$` is the class
