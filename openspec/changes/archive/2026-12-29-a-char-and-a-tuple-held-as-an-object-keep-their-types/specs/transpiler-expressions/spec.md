# transpiler-expressions

## MODIFIED Requirements

### Requirement: A value held as object keeps the type its answers depend on

An enum member, a float and a char boxed into `object`, `ValueType`, `Enum` or an interface SHALL keep their .NET type in the
browser, alone and as an item of a tuple or a pair boxed with them: their `Equals`, `GetHashCode` and `ToString`, a type pattern, a constant pattern, a `switch` over the boxed
value, an unboxing cast, `Convert` and the `Enum` statics that take an `object` SHALL answer as .NET's do, and JSON
SHALL write the value as it was written before it was boxed. `HasFlag` and `CompareTo` on a member held as `Enum`, and
`HasFlag` with a flag held as `Enum`, SHALL answer as .NET's do, a value of another enum refused with .NET's
ArgumentException, and so SHALL `CompareTo` of a member, a float or a char handed a boxed value or a value of another type. What
a pattern binds, tests and relates after it has narrowed a boxed value to an enum, a float or a char SHALL be the value out of its
box, and an order by a boxed key SHALL be by its type's own: a member by its number, a char by its code. A type test of a tuple or
a pair over a value held as `object` SHALL ask how many items it has and what each is, and one of an item nothing in the browser
tells SHALL fail the build with EQ2004, naming the item. A spread SHALL convert each element to the collection's element type, a static that
starts as a constant SHALL be boxed as any other value is, and so SHALL the receiver of an extension over `Enum`,
`object` or an interface called through `?.`. A value held as `ValueType` or `Enum` SHALL equal a string or another
reference type's value, which the type of the argument says it is, only where an `Equals(object)` the app wrote for its
struct says so. `IComparable.CompareTo` SHALL be refused by the build. A char boxed only to be written into a text SHALL be written
as it is, with no box made. A `List<T>` and a `T[]` held as `object` SHALL compare and hash by
reference, and a value tuple by its elements. An anonymous object SHALL never equal a value of another type that
has the same members. The value of a `??` SHALL be converted as C# converts it, boxed where the result is an `object`. A
sequence of members, floats, chars or tuples of them converted to a face that says nothing of what it holds (`IEnumerable`, `IList`,
`ICollection`, `Array`, `object`) SHALL hand over each element in its box to a `foreach`, a `Cast<object>`, an `OfType<object>` and an
`Array.IndexOf`, and out of it where the loop or the `Cast` names its type. A cast to a type parameter SHALL give the value out of
the box it is in, whatever its type. An `Equals` the app wrote for an interface's type SHALL be handed the value as the interface declares it,
in no box.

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

#### Scenario: A char held as an object

- **WHEN** browser-side code asks `o is char`, `o is string`, `o.Equals("a")` and `o as string` over `object o = 'a';`
- **THEN** they answer true, false, false and null, as in .NET; they answered true, true and true, and the text

#### Scenario: What no box says

- **WHEN** browser-side code asks `Any('a') is char` of `object Any<T>(T value) => value`, or `o is char` over `dynamic d = 'a'; object o = d;`
- **THEN** both answer false where .NET answers true: a type parameter's value and a `dynamic` go into an `object` with no type

#### Scenario: A char read as a dynamic

- **WHEN** browser-side code asks `d is 'a'`, `d == 'a'` and `d is char` over `object o = 'a'; dynamic d = o;`
- **THEN** each is true, as in .NET: a `dynamic` holds the char itself, and `o` keeps its box

#### Scenario: A variable lent between an object and a dynamic

- **WHEN** browser-side code lends `object o = 'a';` by `ref`, `out` or `in` to a parameter declared `dynamic`, lends a `dynamic` to one declared
  `object`, or hands `out dynamic d` to a `TryGetValue` of a `Dictionary<string, object>`
- **THEN** what reads the `dynamic` reads the char itself, a write goes to the caller's variable, and `o` keeps its box until it is written, as in .NET

#### Scenario: A dynamic an object reaches through a type alone

- **WHEN** browser-side code asks `d is 'a'` in `string Take(dynamic d)` of a char that reaches it through a `Func<object, string>` made of it, or through
  the `Take(object o)` of an interface it implements, or asks `loose[0] is 'a'` over `List<dynamic> loose = objects;`
- **THEN** it answers false where .NET answers true: C# has the two types for one there, no place converts the value, and it stays in its box

#### Scenario: A member that hands a sequence of chars on

- **WHEN** a page walks `IEnumerable IHolds.All() => All();` over `public char[] All()`, and asks each element `one is char`
- **THEN** each answers true, as in .NET. The same between two properties of one name fails the build with EQ1007, as every pair of members the twin can't hold

#### Scenario: A cast to a text

- **WHEN** browser-side code runs `(string)o` over `object o = 'a';` and over `object o = 1;`, inside a `try` that catches the InvalidCastException
- **THEN** each throws, as in .NET, and `(string)o` over a text or a null gives it; the first gave the text and the second the number

#### Scenario: A spread of a sequence of anything

- **WHEN** browser-side code runs `List<object?> all = [.. letters];` over `IEnumerable letters = new List<char> { 'a' };` and asks `all[0] is char`
- **THEN** the answer is true, as in .NET

#### Scenario: A tuple held as an object

- **WHEN** browser-side code asks `o is (int, char)`, `o is (int, string)` and `(((int, char))o).Item2` over `object o = (1, 'x');`
- **THEN** they answer true, false and `x`, as in .NET; the first two answered true for any value

#### Scenario: A cast to a type parameter

- **WHEN** browser-side code runs `Get<char>(bag, "sep") == ','` over `T Get<T>(Dictionary<string, object> bag, string key) => (T)bag[key]`
- **THEN** it answers true for a bag that holds `','`, as in .NET, and `Get<List<object>>` gives the very list the bag holds, each object in it in its box

#### Scenario: A list walked as a sequence of anything

- **WHEN** browser-side code runs `foreach (object? x in all)` over `IEnumerable all = new List<char> { 'a' };` and asks `x is char`
- **THEN** it answers true, as in .NET, and `foreach (char c in all)` gives the char

#### Scenario: A typed Equals of the app's

- **WHEN** browser-side code runs `v.Equals('a')` over `IEquatable<char> v = new Vowel();`, whose `Equals(char)` compares the char with `'a'`
- **THEN** it answers true, as in .NET: the method is handed a char

#### Scenario: The value of a null-coalescing

- **WHEN** browser-side code asks `(letter ?? (object)"none") is char` over `char? letter = 'a';`
- **THEN** it answers true, as in .NET

#### Scenario: A tuple as a key

- **WHEN** browser-side code adds `(1, 'x')` and `(1, "x")` to a `HashSet<object>`
- **THEN** it holds two, as in .NET; it held one

### Requirement: An unboxing refuses a value of another type

An explicit unboxing conversion the bound tree shows SHALL refuse, with .NET's InvalidCastException and at the
point C# runs it, a value that cannot be a boxed value of its target type: for an integer, a value that is not
an integer of the target's kind inside its range; for a `double` and a `float`, a value that is not a number;
for a `decimal`, a value that is not a decimal; for a `char`, a value that is not one UTF-16 code unit; for a
`bool`, a value that is not a boolean; for an enum, a value that is not of its underlying type; and for a struct
or a record struct of the app's, a value that is not an instance of it. A nullable target SHALL let null
through and check a value as its underlying type is checked, and a target that is not nullable SHALL refuse
null with a NullReferenceException. A target that is a tuple or a pair SHALL refuse a value of another number of items or with an
item of another type, and give the items out of their boxes; an item in no box, from generic code or a server, SHALL pass where the same
value alone does. A value the browser holds alike for two types SHALL pass: an int and a
double of one value are one number. A char that no code of the page boxed, one a server sent in an `object`, arrives as a text of one
character, and SHALL pass as a char too.

#### Scenario: An unboxing named before an argument written after it

- **WHEN** browser-side code runs `Calls.Pair(b: (int)o, a: Seq.Int(1))` over `object o = "text"`, inside a `try`
  that catches the InvalidCastException
- **THEN** the unboxing throws before `Seq.Int(1)` runs, as in .NET; the twin passed the string on and ran it

#### Scenario: A fraction is no int

- **WHEN** browser-side code unboxes `object o = 1.5;` with `(int)o`, `(int?)o` and `(Tone)o`
- **THEN** each throws an InvalidCastException, as in .NET; each handed `1.5` on

#### Scenario: A struct of the app's takes only itself

- **WHEN** browser-side code unboxes `object o = new Duo(1);` with `(Point)o`, and `object p = new Point(3);` with `(Point)p`
- **THEN** the first throws an InvalidCastException and the second gives the point, as in .NET

#### Scenario: What the browser holds alike

- **WHEN** browser-side code unboxes `object o = 2;` with `(double)o`
- **THEN** it gives `2`, where .NET throws: an int and a double of one value are one number in the browser, the
  limit the wiki states

### Requirement: A type pattern tests the type

A type pattern with nothing bound (`o is int`, `int => …`, `case int:`, either side of `or` and
`and`) SHALL test the value's type as a declaration pattern does, read off the type's symbol: a
string, a bool, a long as a BigInt, an integral type as a whole number, a real as a number, and a
decimal and the dates as the runtime's classes. A nullable type (`o is int?`, `o as Tone?`) SHALL be tested as the
type of its value. A `List<T>` SHALL be tested as a JavaScript array, so it is not told from a list of another type, from an
array or from a value tuple held as `object`, which are JavaScript arrays too. An array SHALL be tested so where the type
the value is held as says what its elements are (`IEnumerable<int>` asked for `int[]`), and is not told from a list there;
over any other value (an `object`, an `IEnumerable<object>` asked for `string[]`) the test SHALL be refused with EQ2004,
since no array in the browser says what it holds. A class of .NET's the
browser holds as an object of the runtime's (the dictionaries, the sets, `Queue`, `Stack`, `LinkedList` and its node, a `StringBuilder`, a
`CancellationToken`, its source and its registration) SHALL be tested by the .NET type the value says it is, its type arguments
left out, with no import of the class. A `Lookup<TKey, TElement>` SHALL be tested as a JavaScript array where the value is held as the
`ILookup<TKey, TElement>` it implements, since the browser holds a lookup as the array of its groups. `VisualNode` SHALL be tested as a node of the vocabulary or a component, which the runtime
holds as classes that share no base, and any other class or struct of the vocabulary (a brush, a size, a style) by its class,
unless the browser holds it as its data. A value tuple and a `KeyValuePair` SHALL be tested by how many items the value holds and by
what each one is, and the test refused with EQ2004 where nothing says what an item is. A value already held as the type SHALL be tested for null alone. Any other type, one no
value in the browser says it is (`Uri`, `Guid`, `Enum`, `Array`, a delegate, a `Task`), SHALL be refused with EQ2004 at
the line of the C#, and SHALL never be answered as a null check. A type test against a type parameter (`x is T`, `x as T`,
a type pattern `T t`, a `catch (T e)`) SHALL be refused with EQ2016, which names the parameter, since the browser
carries no type arguments at run time, and SHALL never be answered as a null check.

#### Scenario: A long among ints

- **WHEN** browser-side code asks `o is int or long` of an `object` holding `5L`
- **THEN** the answer is `true`, as in .NET

#### Scenario: A switch over types

- **WHEN** a switch statement over an `object` holding `5` has `case long:` and then `case int:`
- **THEN** the `int` section runs, as in .NET

#### Scenario: A test against a type parameter is refused

- **WHEN** a generic class's method tests `value is T`, `value as T` or a switch arm `T made`
- **THEN** the build fails with EQ2016, naming `T`, once per test

#### Scenario: A test against a class still compiles

- **WHEN** the same class's method tests `value is Shape`, where `Shape` is a class
- **THEN** no EQ2016 is reported

#### Scenario: A nullable type is its value's

- **WHEN** browser-side code asks `o is int?` and `o as Tone?` of an `object` holding `"x"`
- **THEN** the first is false and the second null, as in .NET; both took any value that is not null

#### Scenario: A list

- **WHEN** browser-side code asks `o is List<int>` of an `object` holding `"x"`
- **THEN** the answer is `false`, as in .NET; it was true for any value that is not null

#### Scenario: An array

- **WHEN** browser-side code asks `o is int[]` and `o as int[]` of an `IEnumerable<int>` holding `new[] { 1, 2 }` and of one holding a `HashSet<int>`
- **THEN** the first is true and gives the array, and the second false and null, as in .NET; the build refused both

#### Scenario: An array held as object

- **WHEN** browser-side code writes `o switch { string[] => "texts", int[] => "numbers", _ => "other" }` over an `object`
- **THEN** the build fails with EQ2004, naming the array type, since the first arm would take every array

#### Scenario: A class of .NET's

- **WHEN** browser-side code asks `o is StringBuilder` and `o is Dictionary<string, int>` of an `object` holding `"x"`, and `o as StringBuilder` of one holding `1`
- **THEN** the first two are false and the third null, as in .NET; each took any value that is not null

#### Scenario: A lookup

- **WHEN** browser-side code asks `made is Lookup<string, int>` of an `ILookup<string, int>` holding what `ToLookup` made, and of one holding a class of the app's
- **THEN** the first is true and the second false, as in .NET; the same test of an `object` fails the build with EQ2004

#### Scenario: Any node

- **WHEN** browser-side code asks `o is VisualNode` of an `object` holding a component of the app's, a `Text` and `"x"`
- **THEN** the answers are `true`, `true` and `false`, as in .NET; the third was true

#### Scenario: Which brush it is

- **WHEN** browser-side code asks `brush is DrawingPattern` and `brush is Pattern` of a `Brush` holding a `GridPattern`
- **THEN** the answers are `false` and `true`, as in .NET; the first was true

#### Scenario: The arms of a switch over .NET's classes

- **WHEN** a switch over an `object` holding a `Queue<int>` has an arm for `Stack<int>` and then one for `Queue<int>`
- **THEN** the second arm runs, as in .NET

#### Scenario: A tuple of these types

- **WHEN** browser-side code asks `o is (int, char)` and `o is (int, string)` of an `object` holding `(1, 'x')`, and the first of one holding `"x"`
- **THEN** the answers are `true`, `false` and `false`, as in .NET

#### Scenario: A type no value says it is

- **WHEN** browser-side code asks `o is Uri`, `o is Guid`, `o as Action` or `o is Task` of an `object`
- **THEN** the build fails with EQ2004, naming the type, at that line

#### Scenario: A value held as the type

- **WHEN** browser-side code asks `id is Guid` of a `Guid?` and `go is Action` of an `Action?`
- **THEN** it builds, and the answer is whether the value is there, as in .NET
