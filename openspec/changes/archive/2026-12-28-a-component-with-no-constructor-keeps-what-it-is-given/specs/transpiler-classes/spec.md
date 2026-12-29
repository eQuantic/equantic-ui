## ADDED Requirements

### Requirement: A component takes what its caller assigns, whatever it declares

The twin of a component that can be constructed SHALL have a constructor that applies the object initializer the caller wrote,
or the key its factory hands it, once the component's own members have started, whether or not the component declares a
constructor, a property or a field.

#### Scenario: A component that declares only its Build

- **WHEN** a page constructs `new Rule { Key = "k", GlobalKey = held, Bookmark = "b" }` of a `Rule` that declares nothing but `Build`
- **THEN** the component holds the three in the browser, as in .NET, where it held none

#### Scenario: Through its factory

- **WHEN** a page writes `Rule(key: "k")`
- **THEN** the component's key is `k` in the browser

#### Scenario: A component with fields alone

- **WHEN** a page constructs `new Knob { Level = 3 }` of a component whose only members are fields
- **THEN** `Level` is 3 once the component is built, over what the field starts as
