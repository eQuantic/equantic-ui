## MODIFIED Requirements

### Requirement: Two delegates compare by target and method

Two delegates SHALL be equal when they have the same target and the same method, however they were made and whichever way C# names the method: `==`, `!=`, `Equals`, `object.Equals`, a collection's search and a dictionary's key SHALL find them equal, and `-=` SHALL remove a handler made from the same method group again. That holds for a method a twin carries, for one of .NET's own, an extension's and `base.M`, for a static method named bare or by its class, and for a handler written in an object initializer, which SHALL be the value its expression is, null included. Two overloads SHALL be two methods, and so SHALL one method of a generic interface an object implements for two types. A delegate over a value SHALL be one of its own each time it is made, as .NET boxes the value each time. In generic code, a group of a method whose type argument is a type parameter, or of a generic interface's method that names one, MAY be a delegate of its own each time, and a group of a member `object` declares MAY be a delegate of its own for each type its receiver is known by.

Two delegates of several handlers SHALL be equal when their handlers are, one by one and in order. `+` and `+=` of a delegate SHALL combine invocation lists as `Delegate.Combine` does, and `-` and `-=` SHALL take away the last run of handlers that is the whole list on the right, and nothing where that run is not there, as `Delegate.Remove` does. A delegate of several handlers that nothing holds SHALL be let go though its handlers live, and a target SHALL be let go though delegates were made over it.

#### Scenario: A method group made twice

- **WHEN** a program evaluates `Func<int> m1 = b.M; Func<int> m2 = b.M; m1 == m2`
- **THEN** the answer is True, as in .NET

#### Scenario: A handler removed by its method group

- **WHEN** a program adds `c.OnClick` to an event, removes `c.OnClick` again and raises the event
- **THEN** the handler does not run, as in .NET

#### Scenario: Two handlers removed by one delegate

- **WHEN** a program evaluates `Action all = a + b + c; all -= a + b; all();`
- **THEN** only `c` runs, as in .NET

#### Scenario: A run of handlers that is not there

- **WHEN** a program evaluates `Action all = a + b + c; all -= a + c; all();`
- **THEN** `a`, `b` and `c` run, as in .NET

#### Scenario: Two delegates of the same handlers

- **WHEN** a program evaluates `a + b == a + b`, `a + b == b + a` and `new HashSet<Action> { a + b, a + b }.Count`
- **THEN** the answers are True, False and 1, as in .NET

#### Scenario: A handler that is one of .NET's own methods

- **WHEN** a program evaluates `held += list.Clear; held -= list.Clear;` and runs what is held
- **THEN** `held` is null and the list keeps its items, as in .NET

#### Scenario: One interface of two types

- **WHEN** a program makes `n.Equals` and `s.Equals` of one object held as `IEquatable<int> n` and as `IEquatable<string> s`
- **THEN** each calls the method of its own type, and the two are not equal, as in .NET

#### Scenario: A static method by its class's name

- **WHEN** a class subscribes `Hear` to an event by its bare name and removes `Solo.Hear`
- **THEN** the handler does not run, as in .NET

#### Scenario: A handler in an object initializer

- **WHEN** a component builds `new ScrollView(child) { OnScrolled = Handle }` twice, and `{ OnScrolled = Given() }` where `Given()` answers null
- **THEN** the two handlers are equal, and the third setting is null, as in .NET
