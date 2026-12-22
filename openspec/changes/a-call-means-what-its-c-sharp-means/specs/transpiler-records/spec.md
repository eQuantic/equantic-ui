## MODIFIED Requirements

### Requirement: A mutable struct and a value tuple are copied where C# copies them

A value tuple, and a struct of the compilation that is not readonly, SHALL behave as values: a write of
a member through one name, or a call of a method that writes the value's own state, SHALL NOT show
through any other name the value was assigned, passed, returned or boxed to. The twin SHALL copy on
write: before such a write, the variable, parameter, field or array element that holds the value is
given a copy of it, each value along the path first. The copy SHALL be taken when the write is due, once the value written
or the call's arguments are evaluated, where evaluating them can give the value another name. `this` SHALL be copied where
it leaves its struct's member for a variable, an argument, a return or a boxing, itself or as the branch of a choice, and a
mutating call on a property's or a call's result SHALL run on a copy. A capture SHALL read the variable, as a C# closure does. A write
through a readonly field outside its constructor, a `foreach` or `using` variable, an `in`
parameter, or a path whose evaluation has effects is done in place.

#### Scenario: A tuple and a struct assigned to another variable

- **WHEN** `var u = t; t.Item1 = 9;` over `var t = (1, 2);`, and `var b = a; a.X = 9;` over a mutable struct
- **THEN** `u.Item1` stays `1` and `b.X` keeps its value, as in .NET

#### Scenario: An argument and a mutating method

- **WHEN** a method writes a field of the struct it is passed, and `c.Move(4)` writes `c` after `var d = c;`
- **THEN** the caller's struct keeps its value, and `d` keeps the value `c` had

#### Scenario: A value inside a value, an array element and a class's field

- **WHEN** `l.A.X = 5` after `var m = l;`, `arr[0].X = 7` after `var p = arr[0];`, and `h.P.X = 3` after `var q = h.P;`
- **THEN** `m.A.X`, `p.X` and `q.X` keep their values, as in .NET

#### Scenario: this leaving its member

- **WHEN** `public int Snap() { var copy = this; V = 5; return copy.V; }` runs on a value whose `V` is `1`
- **THEN** it answers `1`, and the value holds `5`

#### Scenario: A value handed over while its member is written

- **WHEN** `a.Value = put.Keep(a)` runs, `Keep` storing the value it is given and answering 5
- **THEN** the value `Keep` stored keeps the `Value` it had, and `a.Value` is 5, as in .NET

#### Scenario: A value handed over as a mutating method's argument

- **WHEN** `a.Add(put.Keep(a))` runs, `Add` writing the value's own state
- **THEN** the value `Keep` stored keeps the state it had

#### Scenario: A value no other name can reach

- **WHEN** `a.Value = 4` runs over a local no lambda names
- **THEN** the module copies the value and writes it with no function around the write

### Requirement: A generic value keeps its closed type wherever it is made

A generic record or struct SHALL carry its closed type where generic code builds it, a generic method's and a generic class's member included, whether the method answers it or hands it back through an `out` or a `ref`, where it is a struct's zero (a `default`, a field's and an array's element), and where it is rebuilt from the wire, so it is never equal to a value of another type argument.

#### Scenario: Built in generic code

- **WHEN** a program evaluates `Make.Boxed(1).Equals((object)new Box<double>(1))`, where `Boxed<T>(T value) => new Box<T>(value)`
- **THEN** the answer is False, as in .NET

#### Scenario: A struct's zero

- **WHEN** a program evaluates `default(Pair<int>).Equals((object)new Pair<double>(0))` and `default(Pair<int>).Equals((object)new Pair<int>(0))`
- **THEN** the answers are False and True, as in .NET

#### Scenario: Handed back through an out

- **WHEN** `Give(1, out var box)` runs over `void Give<T>(T value, out Box<T> box)`, and `Make<int>(1, out _)` over a method that answers a `Box<T>`
- **THEN** neither value equals a `Box<double>`, and each equals a `Box<int>` of the same value

## ADDED Requirements

### Requirement: An indexer of a value writes the variable's own

A write through an indexer a mutable struct declares, plain, compound, a step or a target of a tuple assignment, SHALL write
the variable that holds the value and no other name that does. Its keys and the value written SHALL be evaluated once, before
the variable is given its copy.

#### Scenario: One element

- **WHEN** `var b = a; a[0] = 5;` runs over a struct whose indexer writes its state
- **THEN** `a[0]` is 5 and `b[0]` is what it was, where the browser changed both

#### Scenario: A key that stores the value

- **WHEN** `a[Next()]++` runs, `Next` storing `a`
- **THEN** the value `Next` stored keeps its state, and `Next` has run once

### Requirement: A ref parameter is the caller's variable

A `ref` parameter that holds a mutable struct or a tuple SHALL be the variable its caller handed over: every write of it, a
member or the whole value, SHALL show in that variable when it is made, and in no other name that holds the value. A value
the method takes from it for a variable, an argument, a return, a boxing, a pattern's variable, an operator's operand or the
other side of a `??` SHALL be a copy, and so SHALL what an assignment to it answers. The receiver of an extension declared
over `this ref` or in an `extension(ref …)` block, a constructor's `ref` parameter, and a `ref T` whose argument is a mutable
struct or a tuple SHALL be one too.

#### Scenario: A member written

- **WHEN** `var b = a; Step(ref a);` runs, `Step` adding one to its parameter's `Value`
- **THEN** `a.Value` is one more and `b.Value` is what it was, as in .NET, where the browser changed both

#### Scenario: The whole value written, then a member

- **WHEN** a method runs `c = put.At; c.Value = 5;` over its `ref Cell c`
- **THEN** the caller's variable holds 5 and `put.At` keeps its value

#### Scenario: Two of them swapped

- **WHEN** `Swap(ref a, ref b)` runs, by a temporary or by `(x, y) = (y, x)`
- **THEN** each variable holds what the other held, and writing one afterwards leaves the other

#### Scenario: Read while the method runs

- **WHEN** a lambda that reads `a.Value` is called inside `Step(ref a)`, after `Step` wrote it
- **THEN** it reads the new value

#### Scenario: What an assignment to it answers

- **WHEN** `var kept = c = to; c.Value = 5;` runs over a `ref Cell c`
- **THEN** `kept` holds what `to` held

#### Scenario: A constructor

- **WHEN** `var b = a; new Tally(ref a);` runs, the constructor writing its parameter's `Value`, itself, through `: this(…)` or
  through `: base(…)`
- **THEN** `a` holds what it wrote and `b` is what it was, where the browser changed both

#### Scenario: A generic method

- **WHEN** `Set(ref c, to)` runs over `void Set<T>(ref T slot, T value) => slot = value`, and `c` is written afterwards
- **THEN** `to` is what it was, and a lambda that reads the caller's variable reads the new value

#### Scenario: An extension over this ref

- **WHEN** `a.Reset(b)` runs over `static void Reset(this ref Cell c, Cell to) { c = to; c.Value++; }`
- **THEN** `a` holds the value of `b` with one more, and `b` is what it was
