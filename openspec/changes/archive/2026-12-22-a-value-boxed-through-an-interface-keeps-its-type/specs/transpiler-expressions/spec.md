## MODIFIED Requirements

### Requirement: A value held as object keeps the type its answers depend on

An enum member and a float boxed into `object`, `ValueType`, `Enum` or an interface SHALL keep their .NET type in the
browser: their `Equals`, `GetHashCode` and `ToString`, a type pattern, a constant pattern, a `switch` over the boxed
value, an unboxing cast, `Convert` and the `Enum` statics that take an `object` SHALL answer as .NET's do, and JSON
SHALL write the value as it was written before it was boxed. `HasFlag` and `CompareTo` on a member held as `Enum`, and
`HasFlag` with a flag held as `Enum`, SHALL answer as .NET's do, a value of another enum refused with .NET's
ArgumentException, and so SHALL `CompareTo` of a member or a float handed a boxed value. What a pattern binds, tests and
relates after it has narrowed a boxed value to an enum or a float SHALL be the value out of its box, and an order by a
boxed key SHALL be by its number. A spread SHALL convert each element to the collection's element type, a static that
starts as a constant SHALL be boxed as any other value is, and so SHALL the receiver of an extension over `Enum`,
`object` or an interface called through `?.`. A value held as `ValueType` or `Enum` SHALL equal a string or another
reference type's value, which the type of the argument says it is, only where an `Equals(object)` the app wrote for its
struct says so. `IComparable.CompareTo` SHALL be refused by the build, since a char and a string of one character are one
text in the browser and .NET orders them apart. A `List<T>` and a `T[]` held as `object` SHALL compare and hash by
reference, and a value tuple by its elements. An anonymous object SHALL never equal a value of another type that
has the same members.

#### Scenario: A boxed member is not a string of its name

- **WHEN** browser-side code runs `Enum.IsDefined(typeof(Status), (object)"pending")` and `(Status)(object)"pending"`
- **THEN** the first answers false and the second throws an InvalidCastException, as in .NET; they answered true and the member

#### Scenario: A boxed float and a boxed member print as .NET prints them

- **WHEN** browser-side code writes `object o = 0.1f;` and `object e = Tone.Warm;` into text
- **THEN** they print `0.1` and `Warm`, as in .NET; they printed `0.10000000149011612` and `warm`

#### Scenario: Two lists held as object

- **WHEN** browser-side code compares `object a = new List<int> { 1 }, b = new List<int> { 1 };` with `a.Equals(b)`
- **THEN** it answers false, as in .NET, and `new HashSet<object> { a, b }` holds two; it answered true and one

#### Scenario: A value held as data and an anonymous object

- **WHEN** browser-side code runs `Color.White.Equals((object)new { R = (byte)255, G = (byte)255, B = (byte)255, A = (byte)255 })`
- **THEN** it answers false, as in .NET; it answered true

#### Scenario: A member and a float held as an interface

- **WHEN** browser-side code writes `IFormattable f = Tone.Cool;` and `IFormattable g = 0.1f;` into text, and asks `f.ToString("D", null)`
- **THEN** they print `Cool`, `0.1` and `1`, as in .NET; they printed `cool`, `0.10000000149011612` and `cool`

#### Scenario: An unboxing from an interface

- **WHEN** browser-side code runs `(Tone)c` and `c is Other` over `IComparable c = Tone.Cool;`
- **THEN** the first gives `Cool` and the second false, as in .NET; the first threw an InvalidCastException and the second answered true

#### Scenario: A pattern that goes on after the type

- **WHEN** browser-side code asks `c is Tone { } t && t == Tone.Cool`, `c is Tone and Tone.Cool` and `c is > Tone.Warm` over `IComparable c = Tone.Cool;`
- **THEN** each is true, as in .NET

#### Scenario: A spread into an interface

- **WHEN** browser-side code runs `List<IComparable> all = [.. tones];` over a `Tone[]` and asks `all[0] is Tone`
- **THEN** the answer is true, as in .NET

#### Scenario: A static of an interface

- **WHEN** browser-side code asks `C is Tone` over `static readonly IComparable C = Tone.Cool;`
- **THEN** the answer is true, as in .NET

#### Scenario: An extension through a null-conditional

- **WHEN** browser-side code runs `t?.IsTone()` over `Tone? t = Tone.Cool` and `static bool IsTone(this Enum value) => value is Tone`
- **THEN** it answers true, as in .NET, and null for a `t` that is null

#### Scenario: A char held as ValueType beside a text

- **WHEN** browser-side code runs `v.Equals("a")` and `v.Equals('a')` over `ValueType v = 'a';`
- **THEN** the first answers false and the second true, as in .NET

#### Scenario: A struct whose Equals takes a text

- **WHEN** browser-side code runs `v.Equals("a")` over `ValueType v = new Code("a");`, where `Code` overrides `Equals(object)` and accepts a string of its text
- **THEN** it answers true, as in .NET: the struct's own `Equals` is asked

#### Scenario: A member held as Enum

- **WHEN** browser-side code runs `e.HasFlag(Perm.Write)`, `e.CompareTo(Perm.None)` and `e.HasFlag(Tone.Cool)` over `Enum e = Perm.Read | Perm.Write;`
- **THEN** the first answers true, the second a positive number, and the third throws an ArgumentException naming both enums, as in .NET; the build refused all three
