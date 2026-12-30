## ADDED Requirements

### Requirement: A preview holds what the page imports, whatever its module is called

A compiled preview SHALL hold every type of the project the page reaches, from whichever file declares it, under the name its module has: a
type in upper case, one in lower case, a nested one, a member of a static class that holds no state, and an interface's statics, generic or
not. The compiler SHALL be the one that names a module and says which type it comes from.

#### Scenario: A class in lower case

- **WHEN** a page of `Home.cs` calls `new item().Made()`, and `item.cs` declares `class item`
- **THEN** the preview declares `class item$`, which the page reads

#### Scenario: A method of a static class

- **WHEN** a page calls `Prices.Net(2)`, and another file declares the static class `Prices`, which holds no state
- **THEN** the preview declares `Prices$net`, where the page named a function nothing defined
