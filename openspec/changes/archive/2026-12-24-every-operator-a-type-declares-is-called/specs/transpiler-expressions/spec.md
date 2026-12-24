## ADDED Requirements

### Requirement: Every operator a type declares is called where C# applies it

An operator a type declares in source SHALL be a static of its twin, whatever kind of type it is, a component included, and
whatever the operator, a shift, `&`, `|`, `^`, `true` and `false` included. The binary form, the compound form and the lifted
form SHALL call it. A value of a type that declares `operator true`
SHALL be asked it where C# asks a condition's truth. `a && b` over such a type SHALL answer `a` where `operator false` is
true of it, and `a & b` otherwise. `a || b` SHALL answer `a` where `operator true` is true of it, and `a | b` otherwise. `a` SHALL
be evaluated once, and `b` only where `a` does not decide. Over nullable values the tests SHALL take what is there, null
included, and `&` and `|` SHALL answer null where either value is absent. A compound assignment SHALL convert the value its target
holds to the type the operator takes, and the operator's answer back to the target's type. An operator the twin has no static for SHALL be refused
with EQ1004 where it is applied, and SHALL never be written as JavaScript's own operator. A default member of a generic interface
whose condition asks the interface's own `operator true` SHALL be refused with EQ1008, as one that names a static of it is.

#### Scenario: A component's own operator

- **WHEN** `class Badge : StatelessComponent` declares `public static int operator +(Badge a, int n) => a.Count + n;`, and
  browser-side code computes `new Badge { Count = 2 } + 1`
- **THEN** it is 3, as in .NET, where the twin had no such static and the call threw

#### Scenario: A shift and a bitwise operator

- **WHEN** browser-side code evaluates `a << 2` and `a & b` for a struct whose `operator <<` adds and whose `operator &` adds, over 3 and 2
- **THEN** they answer 5 and 5, as in .NET, where the browser answered 0

#### Scenario: A condition over a type that says when it is true

- **WHEN** `if (answer)` runs over an `Answer` whose `operator true` is false of it
- **THEN** the branch does not run, as in .NET, where every object was true

#### Scenario: The conditional logical operators

- **WHEN** browser-side code evaluates `Of("no") && Of("yes")` over a type whose `operator false` is true of "no"
- **THEN** it answers the first value, and the second is never evaluated, as in .NET

#### Scenario: A compound whose operator answers another type

- **WHEN** `c <<= 2` runs over a struct whose `operator <<` answers an `int` that converts to it implicitly
- **THEN** `c` is the struct the conversion answers, as in .NET, where the browser stored the number

#### Scenario: An operator that writes the value in place

- **WHEN** a page applies `c += 2` to a class that declares `public void operator +=(int n)`
- **THEN** the build fails with EQ1004 at the assignment

### Requirement: A compound assignment behind a null-conditional access computes as one without it

`a?.B op= v` over a member of an object, and `a?[i] op= v` over an element of a one-dimensional array, SHALL compute what
`a.B op= v` and `a[i] op= v` compute over the receiver read once, whatever the operator and the target's type: a type's own
operator, a nullable one, a bool, a fixed-width number, a decimal, an enum, a date and a delegate. The receiver and the index
SHALL be evaluated once, and nothing after a null receiver SHALL be. An entry of a dictionary or of a type's own indexer, an
element counted from the end, and an element of what the receiver holds SHALL be refused there (EQ1004).

#### Scenario: A type's own operator behind a null-conditional access

- **WHEN** `h?.M <<= 2` runs over a `Mark` whose `operator <<` adds, and `none?.M <<= 2` over a null receiver
- **THEN** `h.M` is 5 over 3, as in .NET, where the browser stored 0, and the second does nothing

#### Scenario: A number behind a null-conditional access

- **WHEN** `a?[0] += 10` runs over a `byte[]` that holds 250, and `b?[0] /= 2` over an `int[]` that holds 5
- **THEN** they hold 4 and 2, as in .NET, where the browser held 260 and 2.5

### Requirement: A logical operator over a nullable bool is three-valued

`&`, `|` and `^` over a `bool?`, and their compound assignments, SHALL answer `true`, `false` or null as C# does: `|` true where
either side is true, `&` false where either side is false, and null where a side is absent and the other does not
decide. Both sides SHALL be evaluated, in order. `!` over a `bool?` that is absent SHALL answer null.

#### Scenario: The truth table

- **WHEN** browser-side code evaluates `null & false`, `null | true`, `null & true`, `null | false` and `null ^ true` over `bool?`
- **THEN** they answer False, True, null, null and null, as in .NET, where the browser answered 0 and 1
