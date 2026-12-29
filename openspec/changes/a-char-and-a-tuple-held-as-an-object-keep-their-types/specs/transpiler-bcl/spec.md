# transpiler-bcl

## MODIFIED Requirements

### Requirement: Object.Equals and an inherited Equals answer as .NET's

`object.Equals(a, b)`, `Object.Equals(a, b)`, `System.Object.Equals(a, b)` and bare `Equals(a, b)` SHALL
answer what .NET's `object.Equals(object, object)` answers: true when both are null or the same
reference, false when one is null, and otherwise the first parameter's own `Equals(object)`, whatever the
second operand is and in whichever order the call names the two, evaluating both arguments as written, and
SHALL find a value whose type refuses every other (a number, a char, a bool, an enum, a tuple, a struct
that does not override `Equals`, a string, an anonymous object) unequal to one whose type is known to be
another, a byte and an int or a char and a string included. An instance `Equals(object)` inherited from
`object` SHALL answer as .NET's: by reference for an array, a list, a `StringBuilder` and a class that
does not override `Equals`, through the override where one exists, and on an `object` receiver by what
the value turns out to be, a tuple held as `object` compared by its elements. Where either value's type
before C# boxed it is an array, a list or a class that does not override `Equals`, the comparison SHALL be
by reference or through the other value's own override. A char, a float and an enum's member held as `object`, alone or
in a tuple, SHALL equal a value of their own type alone, and a list in such a tuple itself alone. Calling `Equals` or `ToString` on a null reference
receiver (a record, a plain class, an interface, a `string` or an `object`, a method group included)
SHALL throw `NullReferenceException` after evaluating any argument, while an interpolation hole and a
concatenation of null write nothing.

#### Scenario: Static object.Equals across values, nulls and types

- **WHEN** `object.Equals(1, 1)`, `Object.Equals(null, null)`, `System.Object.Equals("a", null)`,
  `object.Equals(new P(1), new P(1))`, `object.Equals((byte)1, 1)`, `object.Equals('a', "a")`,
  `object.Equals((1, 2), new[] { 1, 2 })` and bare `Equals("x", "x")` run
- **THEN** they answer true, true, false, true, false, false, false and true, as in .NET; the browser
  threw `object is not defined` or `Object.equals is not a function`

#### Scenario: The first parameter's Equals decides

- **WHEN** `object.Equals(objB: "x", objA: m)` and `object.Equals(any, (1, 2))` run over an instance `m`
  of a class whose `Equals(object)` accepts `"x"` and an instance `any` of one whose `Equals(object)`
  answers true
- **THEN** they answer true and true, as in .NET, `"x"` evaluated before `m`; the browser asked the
  string's equality and the tuple's

#### Scenario: Inherited Equals on a class, a StringBuilder and a list

- **WHEN** `c1.Equals(c1)`, `c1.Equals(c2)`, `sb.Equals(sb)`, `l1.Equals((object)l2)`,
  `object.Equals(l1, l2)` and `o.Equals(l2)` run over `var c1 = new C(); var c2 = new C(); var sb = new StringBuilder("a");`
  and `var l1 = new List<int> { 1 }; var l2 = new List<int> { 1 }; object o = l1;`
- **THEN** they answer true, false, true, false, false and false, as in .NET; the browser refused
  `StringBuilder.Equals`, threw `c1.equals is not a function`, and compared the two lists by their items

#### Scenario: A tuple held as object

- **WHEN** `new HashSet<object> { (1, 2) }.Contains((1, 2))`, `new object[] { (1, 2), (1, 2) }.Distinct().Count()`
  and `a.Equals(b)` run over `object a = (1, 2), b = (1, 2);`
- **THEN** they answer true, 1 and true, as in .NET

#### Scenario: A list inside a tuple held as object

- **WHEN** `a.Equals(b)`, `a.Equals((1, list))` and `new HashSet<object> { (1, list), (1, same) }.Count` run over
  `var list = new List<int> { 1 }; var same = new List<int> { 1 }; object a = (1, list), b = (1, same);`
- **THEN** they answer false, true and 2, as in .NET, since a list is equal to itself alone; the browser compared the two lists by
  their items

#### Scenario: Equals and ToString on a null record or class instance

- **WHEN** `p.Equals(null)`, `p.Equals(Step())`, `p.ToString()`, `c.ToString()`, `s.ToString()` and
  `o.ToString()` run over `P? p = null; C? c = null; string? s = null; object? o = null;`
- **THEN** each throws `NullReferenceException`, `Step()` running before `p.Equals(Step())` throws, while
  `$"{p}{c}{s}{o}"` and `"" + p + c` answer `""`, as in .NET; the browser answered false, `"null"` and `""`

### Requirement: Convert to an integer rounds and checks as the overload C# bound does

`Convert.To<integer>` of a value that is not text SHALL answer what the overload C# bound answers: a double
or a float rounded half to even, a decimal by `decimal.Round`, a char as its code unit, a bool as 1 or 0, an
integer as itself, each inside the target's range or refused with .NET's OverflowException in its words, a
`long` or a `ulong` target held as a BigInt. An `object`, a nullable and an enum, which C# boxes for the
`object` overload, SHALL be read by what they hold when the call runs: a null as 0, a text as the type's
`Parse` reads it in the culture the call names, a number as the type it holds. `Convert.ToDouble`, `ToSingle`,
`ToBoolean` and `ToChar` of an `object` SHALL read it the same way. A char held in an `object` SHALL be read as the char it is:
its code into an integer, and refused with .NET's InvalidCastException into a real number, a bool and a date.

#### Scenario: Out of range

- **WHEN** `Convert.ToByte(300)` runs
- **THEN** it throws "Value was either too large or too small for an unsigned byte.", as .NET does; it
  answered 300

#### Scenario: A narrow width of a double

- **WHEN** `Convert.ToInt16(1e10)` runs
- **THEN** it throws "Value was either too large or too small for an Int32.", as .NET does, whose overload
  goes through `ToInt32(double)`

#### Scenario: A long

- **WHEN** `Convert.ToInt64(2.5) + 1L` runs
- **THEN** it answers 3, as .NET does; it threw a TypeError for mixing a number with a BigInt

#### Scenario: A decimal and a char

- **WHEN** `Convert.ToInt32(3.5m)` and `Convert.ToInt32('A')` run
- **THEN** they answer 4 and 65, as .NET does; they answered the Decimal 3.5 and the text "A"

#### Scenario: A text held in an object

- **WHEN** `object o = "1,5"; Convert.ToInt32(o, CultureInfo.InvariantCulture)` runs
- **THEN** it throws "The input string '1,5' was not in a correct format.", as .NET does

### Requirement: A primitive's Equals answers by its own type

`Equals` on `bool`, `char`, every integer width, `float`, `double` and `decimal`, typed or taking `object`, SHALL build, and `Equals(object)` SHALL be true only for an equal value of the receiver's own type, with both values evaluated, the receiver first. The other value's type SHALL be read from the bound tree before C# boxed it. A `double` and a `float` SHALL find NaN equal to NaN. A value already held as `object` SHALL compare by what it holds, where an int and a double of one value cannot be told apart. A char held so is no text.

#### Scenario: A value of another type

- **WHEN** a program evaluates `1.Equals((object)1.0)`, `'a'.Equals((object)"a")` or `1.Equals((object)1L)`
- **THEN** the answer is False, as in .NET

#### Scenario: Every primitive builds

- **WHEN** a program evaluates `((byte)1).Equals((object)(byte)1)`, `1m.Equals((object)1m)` or `double.NaN.Equals((object)double.NaN)`
- **THEN** the build succeeds and the answer is True, as in .NET

#### Scenario: Both values are evaluated

- **WHEN** a program evaluates `A().Equals((object)B())`, where `A` returns an int and `B` a double
- **THEN** `A` runs, then `B`, and the answer is False
