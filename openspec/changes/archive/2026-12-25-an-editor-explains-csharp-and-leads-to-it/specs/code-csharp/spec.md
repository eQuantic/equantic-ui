## ADDED Requirements

### Requirement: A name says what it is

A file of a project SHALL answer a hover with the signature of what is named there, as the call binds it, and its documentation.
A caret right after a name SHALL be on it. A comment, a word of the language and a name that binds to nothing SHALL answer none.

#### Scenario: An overload

- **WHEN** the pointer rests on `Grow` in `c.Grow("twice")`, and `Grow` takes an `int` or a `string`
- **THEN** the card says the one that takes a `string`, with its documentation

### Requirement: A call says its signatures

Inside a list of arguments, of an index, of an attribute or of type arguments, a file SHALL answer the signatures that can be
called there, those the code can reach and no other, with the parameter of the argument at the caret in each. An index that an
initializer sets SHALL be one of what is being made. The one that applies SHALL be the one the call binds to, and, while it is not
whole, the first whose parameters take what is written. Where the innermost list can call nothing, the signatures SHALL be those
of the list around it. A list SHALL be one from its opening character on, whatever C# reads there until it is whole: the empty
brackets an editor closes where a statement starts, and type arguments with no `>` yet. Each signature SHALL say its documentation,
with what it inherits where it says so, and a member with none the one of what it overrides or implements.

#### Scenario: The second argument

- **WHEN** `c.Grow("a", ` is typed, and `Grow` takes nothing, an `int`, or a `string` and a `bool`
- **THEN** the panel shows the third, with its `bool` marked

#### Scenario: An argument by its name

- **WHEN** the caret is on `true` in `c.Grow(twice: true, by: "")`
- **THEN** the parameter marked is `twice`, wherever it stands in the signature

#### Scenario: An index inside a call

- **WHEN** the caret is on the index of an array in `c.Grow(names[0], `
- **THEN** the panel stays on `Grow`, since an array's index has no signature

#### Scenario: An index in an initializer

- **WHEN** `new Dictionary<string, int> { [` is typed
- **THEN** the panel shows the dictionary's index, with its `key` marked

#### Scenario: An index that starts a statement

- **WHEN** `d[` is typed on a line of its own, `d` is a `Dictionary<string, int>`, and the editor closes the bracket
- **THEN** the panel shows the dictionary's index, with its `key` marked

#### Scenario: Type arguments being typed

- **WHEN** `N<int, ` is typed, and `N` takes two type arguments
- **THEN** the panel shows `N<T, U>`, with its `U` marked

#### Scenario: A comparison

- **WHEN** `list.Count < ` is typed
- **THEN** no panel shows for the `Count<TSource>` of LINQ

#### Scenario: A summary that inherits a part

- **WHEN** a method's comment is `<summary>First. <inheritdoc cref="O" path="/summary"/></summary>`
- **THEN** the panel says `First.` and the words of the summary of `O`

#### Scenario: A method with no comment of its own

- **WHEN** `b.N(` is typed, and `N` has no comment and implements one of an interface that has
- **THEN** the panel says the words of the interface's

#### Scenario: A static method

- **WHEN** a static method calls `N(`, and its class has an instance `N` and a static one
- **THEN** the panel shows the static one alone

#### Scenario: The statements of a lambda

- **WHEN** the caret is on a statement of a lambda given to `Task.Run`
- **THEN** no panel shows for `Task.Run`

### Requirement: A name leads to where it is written

A file SHALL answer every place of the project a name is defined at, each part of a partial type or member among them; the
definition of its type, through an array, a task or a collection of the framework; and what implements or overrides it. References
SHALL be those of the whole project, its declarations among them. A caret right after a name SHALL be on it, whatever stands after
it, and a name alone in a tuple or an anonymous object SHALL lead to what it reads. A place in an assembly, or in what the project
writes itself, SHALL NOT be answered.

#### Scenario: A partial type

- **WHEN** the definition of `Circle` is asked for, and two files declare a part of it
- **THEN** both parts are answered, each with the name of its file

#### Scenario: A caret between a name and an operator

- **WHEN** the definition is asked for with the caret after `i` in `i++`
- **THEN** it is where `i` is declared

#### Scenario: A swap

- **WHEN** the definition of the first `a` in `(a, b) = (b, a)` is asked for
- **THEN** it is where `a` is declared, and not the tuple's element

#### Scenario: A name in two scopes

- **WHEN** the references of a local `a` are asked for, and another block of the method declares its own `a`
- **THEN** the other's are not among them

### Requirement: The symbols and the folds are the syntax's

A file SHALL answer what it declares as a tree, each with its kind, its type and its parameters, and what of it folds, from its
syntax alone, so a file that does not compile has both. A body SHALL fold onto the line that names it, and take the line of its
closing brace when nothing goes on after it there and no other body folds onto that line.

#### Scenario: A brace on its own line

- **WHEN** a method's brace opens on the line under its name, and the method is folded
- **THEN** one line is left, the one with its name

#### Scenario: A condition of several lines

- **WHEN** an `if` tests a lambda whose brace closes on a line of its own, and its body opens on the next
- **THEN** the lambda folds onto the line that opens it, and the body onto the one that ends the condition

#### Scenario: An else

- **WHEN** the body before `} else {` is folded
- **THEN** the line with `} else {` stays
