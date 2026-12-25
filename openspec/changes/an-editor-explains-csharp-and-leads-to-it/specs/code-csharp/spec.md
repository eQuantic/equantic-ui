## ADDED Requirements

### Requirement: A name says what it is

A file of a project SHALL answer a hover with the signature of what is named there, as the call binds it, and its documentation.
A caret right after a name SHALL be on it. A comment, a word of the language and a name that binds to nothing SHALL answer none.

#### Scenario: An overload

- **WHEN** the pointer rests on `Grow` in `c.Grow("twice")`, and `Grow` takes an `int` or a `string`
- **THEN** the card says the one that takes a `string`, with its documentation

### Requirement: A call says its signatures

Inside a list of arguments, of an index, of an attribute or of type arguments, a file SHALL answer the signatures that can be
called there, those the code can reach and no other, with the parameter of the argument at the caret in each. The one that applies
SHALL be the one the call binds to, and, while it is not whole, the first whose parameters take what is written. Where the
innermost list can call nothing, the signatures SHALL be those of the list around it.

#### Scenario: The second argument

- **WHEN** `c.Grow("a", ` is typed, and `Grow` takes nothing, an `int`, or a `string` and a `bool`
- **THEN** the panel shows the third, with its `bool` marked

#### Scenario: An argument by its name

- **WHEN** the caret is on `true` in `c.Grow(twice: true, by: "")`
- **THEN** the parameter marked is `twice`, wherever it stands in the signature

#### Scenario: An index inside a call

- **WHEN** the caret is on the index of an array in `c.Grow(names[0], `
- **THEN** the panel stays on `Grow`, since an array's index has no signature

#### Scenario: A static method

- **WHEN** a static method calls `N(`, and its class has an instance `N` and a static one
- **THEN** the panel shows the static one alone

#### Scenario: The statements of a lambda

- **WHEN** the caret is on a statement of a lambda given to `Task.Run`
- **THEN** no panel shows for `Task.Run`

### Requirement: A name leads to where it is written

A file SHALL answer every place of the project a name is defined at, each part of a partial type or member among them; the
definition of its type, through an array, a task or a collection of the framework; and what implements or overrides it. References
SHALL be those of the whole project, its declarations among them. A place in an assembly, or in what the project writes itself,
SHALL NOT be answered.

#### Scenario: A partial type

- **WHEN** the definition of `Circle` is asked for, and two files declare a part of it
- **THEN** both parts are answered, each with the name of its file

#### Scenario: A name in two scopes

- **WHEN** the references of a local `a` are asked for, and another block of the method declares its own `a`
- **THEN** the other's are not among them

### Requirement: The symbols and the folds are the syntax's

A file SHALL answer what it declares as a tree, each with its kind, its type and its parameters, and what of it folds, from its
syntax alone, so a file that does not compile has both. A body SHALL fold onto the line that names it, and take the line of its
closing brace when nothing goes on after it there.

#### Scenario: A brace on its own line

- **WHEN** a method's brace opens on the line under its name, and the method is folded
- **THEN** one line is left, the one with its name

#### Scenario: An else

- **WHEN** the body before `} else {` is folded
- **THEN** the line with `} else {` stays
