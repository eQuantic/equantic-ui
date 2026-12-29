## MODIFIED Requirements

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
unless the browser holds it as its data. A value already held as the type SHALL be tested for null alone. Any other type, one no
value in the browser says it is (`Uri`, `Guid`, `Enum`, `Array`, a delegate, a tuple, a `Task`), SHALL be refused with EQ2004 at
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

#### Scenario: A type no value says it is

- **WHEN** browser-side code asks `o is Uri`, `o is Guid`, `o as Action` or `o is Task` of an `object`
- **THEN** the build fails with EQ2004, naming the type, at that line

#### Scenario: A value held as the type

- **WHEN** browser-side code asks `id is Guid` of a `Guid?` and `go is Action` of an `Action?`
- **THEN** it builds, and the answer is whether the value is there, as in .NET
