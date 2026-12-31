# transpiler-sequences Specification

## Purpose
How eqc lets C# read a sequence in the browser as .NET reads it: LINQ over any collection the
browser holds, whatever its shape there, a string as its UTF-16 chars, and the new array LINQ
materializes.

## Requirements

### Requirement: LINQ reads any sequence

A LINQ operator SHALL read its source as the sequence .NET enumerates, whatever the browser holds it
as: an array or a list as it is, a set, a dictionary's pairs and the runtime's sorted set, sorted
dictionary, sorted list, queue, stack and linked list by their own enumeration, and a string by its
UTF-16 code units. A value that is not a sequence SHALL be refused loudly rather than read as empty.

#### Scenario: A queue and a dictionary

- **WHEN** browser-side code computes `q.Where(x => x > 4).Sum() * 10 + q.First()` over
  `new Queue<int>(new[] { 4, 5, 6 })`, and `d.First(kv => kv.Key == "b")` over a dictionary of `a`
  and `b`
- **THEN** the answers are `114` and the pair of `b`, as in .NET

#### Scenario: A stack in its order

- **WHEN** browser-side code computes `t.First() * 10 + t.Last()` over `new Stack<int>(new[] { 1, 2, 3 })`
- **THEN** the answer is `31`, the top first, as in .NET

### Requirement: A string is a sequence of chars

A string read as a sequence, by LINQ, a `foreach` or `ToCharArray`, SHALL give its UTF-16 code units.
`new string(char[])` and `new string(char[], int, int)` SHALL build the text of their chars, a null
array building the empty string, and a char static handed over as a delegate SHALL be the method,
spelled through its type or under `using static System.Char`.

#### Scenario: A surrogate pair

- **WHEN** browser-side code counts the iterations of `foreach (var c in "a😀")`
- **THEN** the count is `3`, as in .NET

#### Scenario: A method group

- **WHEN** browser-side code computes `"a1b2".Count(char.IsDigit)`
- **THEN** the answer is `2`, as in .NET

### Requirement: What LINQ materializes is a copy

`ToList()` and `ToArray()`, LINQ's and a BCL collection's own, SHALL answer a new array of the source's
elements, however the source's static type hides it and whichever operator produced it.

#### Scenario: A list behind a read-only face

- **WHEN** browser-side code sorts `r.ToList()`, where `IReadOnlyCollection<int> r` holds a list
- **THEN** the list keeps its order, as in .NET

### Requirement: A LINQ argument is evaluated once, in C#'s order

The source of a LINQ call and each of its arguments SHALL be evaluated once, in the order C# evaluates them, whatever the lowering does with them per element. A lambda written in place MAY be made again per element, since nothing can tell.

#### Scenario: A second sequence that is a call

- **WHEN** `new[] { 1, 2, 3, 4 }.Intersect(Other())` runs, where `Other` counts its calls
- **THEN** `Other` has run once, as in .NET, and so it has for `Except`

#### Scenario: A source named twice

- **WHEN** `Items().Average()` runs, where `Items` counts its calls
- **THEN** `Items` has run once, as in .NET

#### Scenario: A selector that is a call

- **WHEN** `new[] { 1, 2, 3 }.Sum(Make())` or `GroupBy(Key())` runs, where the factory counts its calls
- **THEN** the factory has run once, as in .NET

#### Scenario: A selector held in a variable

- **WHEN** `new[] { 1, 2, 3 }.Sum(selector)` runs, where `selector` reassigns its own variable on its
  first call
- **THEN** every element goes through the delegate passed, and the sum is 6, as in .NET

#### Scenario: A second sequence with a lowering of its own

- **WHEN** `new[] { 1, 2, 3 }.Intersect(Other().DistinctBy(x => x))` runs, where `Other` counts its calls
- **THEN** `Other` has run once, as in .NET, and so it has for `Except`

#### Scenario: Eleven ordering keys

- **WHEN** an `OrderBy` is followed by ten `ThenBy`
- **THEN** the module parses, and the order is .NET's

#### Scenario: A source a selector reassigns

- **WHEN** `xs.Average(x => { xs = new[] { 1 }; return x; })` runs over `{ 1, 2, 3, 4 }`
- **THEN** it answers 2.5, as in .NET, which read `xs` once

#### Scenario: A string that quotes a lowering's own name

- **WHEN** `new[] { 1, 2, 3, 4 }.Intersect(Other("$x"))` runs, where `Other` counts its calls
- **THEN** `Other` has run once, as in .NET, and so it has when the string is interpolated

#### Scenario: A source bound once keeps its type

- **WHEN** a shared component computes `Items().Average()`, where `Items()` answers a `List<int>`
- **THEN** the module eqc writes passes the runtime's strict tsc: the source is bound bare, typed by
  the list, so the callback the lowering hands it is typed too

### Requirement: A LINQ operator takes a comparer the collection fence passes

A comparer handed to `ToDictionary`, `ToLookup`, `GroupBy`, `Distinct`, `ToHashSet` or `SequenceEqual`
SHALL pass the fence a collection's construction passes: one that asks for the key type's default
equality (`EqualityComparer<T>.Default`, a null comparer, or `StringComparer.Ordinal` for a string) SHALL
answer as the operator does without it, its selectors in their parameters whether named or not, and any
other SHALL fail the build with EQ2007, never be dropped or called as a selector.

#### Scenario: An ordinal dictionary

- **WHEN** browser-side code computes `new[] { "a", "bb" }.ToDictionary(w => w, StringComparer.Ordinal)` and reads its `"bb"` entry and its count
- **THEN** the answer is `bb|2`, as in .NET

#### Scenario: A lookup with a comparer

- **WHEN** browser-side code computes `new[] { "a", "bb", "cc" }.ToLookup(w => w.Length, EqualityComparer<int>.Default)` and joins its group of 2
- **THEN** the answer is `bb,cc`, as in .NET

#### Scenario: A comparer that changes equality

- **WHEN** a component computes `words.Distinct(StringComparer.OrdinalIgnoreCase)`
- **THEN** the build fails with EQ2007 at the comparer

#### Scenario: Arguments named out of order

- **WHEN** browser-side code computes `new[] { "a", "bb", "cc" }.GroupBy(comparer: EqualityComparer<int>.Default, keySelector: w => w.Length)` and joins each key with its count
- **THEN** the answer is `1:1,2:2`, as in .NET

#### Scenario: Sequences compared with the default comparer

- **WHEN** browser-side code computes `new[] { 1, 2 }.SequenceEqual(new[] { 1, 3 }, EqualityComparer<int>.Default)`
- **THEN** the answer is false, as in .NET

### Requirement: A class that implements IEnumerable<T> is enumerated as its GetEnumerator() says

A class, a record or a struct that implements `IEnumerable<T>`, or only `IEnumerable`, SHALL be
enumerated in the browser by a `foreach`, a spread, `string.Join` and every LINQ operator as its own
`GetEnumerator()` says, each through the one C# binds for it: a `foreach` over the class through the
type's own public `GetEnumerator()` where it has one, and LINQ, a spread, `string.Join` and a `foreach`
over the interface through the interface's implementation, explicit or not, so that the two walk
different sequences where they answer differently. Through the enumerator an iterator method fills, or
one the app writes, a class that is its own enumerator included, it SHALL be walked by its `MoveNext`
and `Current` and disposed when the walk ends, however it ends. A derived type SHALL be enumerated
through its override of the method. The non-generic `IEnumerable.GetEnumerator()` beside the generic
interface's member, and an explicit `Current` beside a public one, SHALL NOT replace the member that
answers that name.

#### Scenario: A foreach over an iterator method

- **WHEN** `class Bag : IEnumerable<int>` adds `x * 10` to a list in its `Add`, yields the list in its
  `GetEnumerator()` and implements `IEnumerable.GetEnumerator()` explicitly, and
  `var bag = new Bag(); bag.Add(3); var t = 0; foreach (var x in bag) t += x; return t;`
- **THEN** it answers `30`, as .NET does, where it threw

#### Scenario: string.Join and LINQ

- **WHEN** `var bag = new Bag(); bag.Add(1); bag.Add(2); return string.Join(",", bag);` and
  `new Bag { 1, 2, 3 }.Where(x => x > 10).Sum()`
- **THEN** they answer `10,20` and `50`, as .NET does

#### Scenario: An enumerator the app wrote

- **WHEN** `class Countdown : IEnumerable<int>` returns a `CountdownEnumerator : IEnumerator<int>`
  that counts down and counts its `Dispose` calls, and a `foreach` over `new Countdown(5)` breaks at 4
- **THEN** the loop stops at 4 and the enumerator is disposed once, as .NET disposes it

#### Scenario: A public GetEnumerator that returns a struct

- **WHEN** `class Fast : IEnumerable<int>` declares `public Walk GetEnumerator() => new Walk(3);`, where
  `struct Walk : IEnumerator<int>` answers 2, 4 and 6, beside the explicit `IEnumerable<int>` and
  `IEnumerable` ones, and a `foreach`, `string.Join` and `Sum()` walk it
- **THEN** they answer 12, `2,4,6` and 12, as .NET does, where the explicit one replaced the public one,
  called itself and ran out of stack

#### Scenario: A public GetEnumerator and an explicit one that walk different sequences

- **WHEN** `class Split : IEnumerable<int>` yields 1 from its public `GetEnumerator()` and 2 from its
  explicit `IEnumerable<int>.GetEnumerator()`
- **THEN** a `foreach` over `new Split()` walks 1, and a `foreach` over it as `IEnumerable<int>`,
  `string.Join`, `Sum()`, a spread and `new List<int>(split)` walk 2, as .NET does, where every one of
  them walked the public one

### Requirement: A sequence its twin would walk otherwise is refused

A twin has one iteration, which LINQ, a spread, `string.Join` and a `foreach` over each interface of
the type walk, and one `Current`. eqc SHALL refuse with EQ1007 a type that implements `IEnumerable<T>`,
or `IEnumerator<T>`, over two types, and a non-generic `IEnumerable.GetEnumerator()` or a `Current` the
twin holds as one with the member it keeps, where that member does not hand back what the kept one
answers. One that returns what the kept member returns, through it, a cast to the interface included,
SHALL be held as one and SHALL NOT be refused, declared by the type or by an interface it takes, and
through a member that interface gives a body to, whose answer is the type's own. A type
whose generic `GetEnumerator()` is an interface's SHALL be walked as that says, and the first class that takes both members from interfaces SHALL be refused
where they disagree, and no class below it again.

#### Scenario: Two IEnumerable<T>

- **WHEN** `class Both : IEnumerable<int>, IEnumerable<string>` implements each explicitly
- **THEN** the build fails with EQ1007, naming both interfaces, where LINQ over one of them walked the
  other's sequence

#### Scenario: A non-generic GetEnumerator of its own

- **WHEN** `class Odd : IEnumerable<int>` yields 1 from its public `GetEnumerator()` and `"x"` from its
  explicit `IEnumerable.GetEnumerator()`
- **THEN** the build fails with EQ1007, where a `foreach` over it as `IEnumerable` walked 1 for .NET's `x`

#### Scenario: A Current of its own

- **WHEN** an enumerator's explicit `object IEnumerator.Current => "other";` stands beside its public
  `int Current`
- **THEN** the build fails with EQ1007, where a walk of it as `IEnumerable` read the public one

#### Scenario: Members that hand back the kept one's answer

- **WHEN** `IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();`,
  `IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<string>)this).GetEnumerator();` and
  `object IEnumerator.Current => Current;`
- **THEN** each is held as one with the member it hands back, and the type builds

#### Scenario: An interface that hands back the generic one's answer

- **WHEN** `interface ISeq : IEnumerable<int> { IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }` is taken by a class whose `GetEnumerator()` yields 1 and 2
- **THEN** the class builds, and a `foreach` and `Sum()` over it answer `3`, as in .NET, where the build failed with EQ1007

#### Scenario: An interface whose two enumerators disagree

- **WHEN** an interface over `IEnumerable<int>` yields 1 from `GetEnumerator()` and 9 from its `IEnumerable.GetEnumerator()`, a class takes it, and another derives from that class
- **THEN** the build fails with one EQ1007, at the first class, where a `foreach` over it as `IEnumerable` answered 1 for .NET's 9

#### Scenario: An interface that answers both

- **WHEN** an interface over `IEnumerable<int>` implements both `GetEnumerator()` and a class takes it with none of its own
- **THEN** a `foreach`, a spread and LINQ over the class walk the interface's sequence, as in .NET

### Requirement: A LINQ overload answers as its own .NET overload

A LINQ call SHALL be lowered as the overload C# binds, never as a sibling it resembles, and SHALL answer
what that overload answers in .NET, each argument filling the parameter it binds to however it is
written, named or under a null-conditional. `FirstOrDefault`, `LastOrDefault` and `SingleOrDefault`
handed a default value SHALL answer the element when there is one, a null element included, and the
default otherwise, `SingleOrDefault` refusing a second element or a second match with .NET's
`InvalidOperationException`. `Zip(second)`
SHALL answer pairs and `Zip(second, third)` triples, as many as the shortest sequence holds. `Average`
SHALL compute the mean in the element's type: an `int` and a `long` summed exactly, in a checked long,
and divided as a double, a `float`
rounded to a single, a `decimal` as a decimal, a nullable over its values alone and null when it has
none, and an empty sequence refused with an `InvalidOperationException` where the answer is not
nullable. `SequenceEqual` SHALL compare by the element type's default equality.

#### Scenario: A default value

- **WHEN** browser-side code computes `new int[0].FirstOrDefault(9)` and `new[] { 1, 2, 3 }.LastOrDefault(x => x > 5, 9)`
- **THEN** both answer 9, as in .NET

#### Scenario: A null element is an element

- **WHEN** browser-side code computes `new string[] { null }.FirstOrDefault("x") ?? "null"`
- **THEN** the answer is `null`, as in .NET

#### Scenario: A second match

- **WHEN** browser-side code computes `new[] { 1, 2, 3 }.SingleOrDefault(x => x > 1, 9)`
- **THEN** it throws the `InvalidOperationException` .NET throws, "Sequence contains more than one matching element"

#### Scenario: A selector named first

- **WHEN** browser-side code computes `new[] { 0 }.Zip(resultSelector: S(), second: B()).Sum()`, where `S` and `B` record their calls
- **THEN** the answer is 1 and `S` ran before `B`, as in .NET

#### Scenario: A string under a null-conditional

- **WHEN** browser-side code computes `a?.Zip("\U0001F600").Count()` where `a` is `new[] { 1, 2 }`
- **THEN** the answer is 2, the string's two UTF-16 code units, as in .NET

#### Scenario: Three sequences zipped

- **WHEN** browser-side code computes `new[] { 1, 2, 3 }.Zip(new[] { 4, 5, 6 }, new[] { 7, 8, 9 }).Sum(t => t.First * t.Second * t.Third)`
- **THEN** the answer is 270, as in .NET

#### Scenario: The mean of longs

- **WHEN** browser-side code computes `new[] { 1L, 2L, 4L }.Average()` and `new long?[] { 1, null, 4 }.Average()`
- **THEN** the answers are 2.3333333333333335 and 2.5, as in .NET

#### Scenario: An empty mean

- **WHEN** browser-side code computes `new int[0].Average()`
- **THEN** it throws the `InvalidOperationException` .NET throws, with its message

#### Scenario: Sequences of values

- **WHEN** browser-side code computes `new[] { 1.0m }.SequenceEqual(new[] { 1.00m })` and `new[] { double.NaN }.SequenceEqual(new[] { double.NaN })`
- **THEN** both answer true, as in .NET

#### Scenario: Sequences of arrays

- **WHEN** browser-side code computes `new[] { a }.SequenceEqual(new[] { new[] { 1 } })` where `a` is `new[] { 1 }`
- **THEN** the answer is false, as in .NET, which compares the arrays by reference

### Requirement: A grouping in a type-checked module passes tsc

A `GroupBy` or a `ToLookup` in a module eqc writes with type annotations SHALL pass the runtime's
strict `tsc`, its groups read as sequences and its lookup by key.

#### Scenario: A shared component that groups

- **WHEN** a shared component computes `items.GroupBy(x => x).Count()` and `items.ToLookup(x => x)[key]`
- **THEN** the module eqc writes passes the runtime's strict tsc

### Requirement: LINQ finds a key and an element as the type's default comparer does

Every LINQ operator that holds a key or an element SHALL find it as `EqualityComparer<T>.Default` finds
it, by the decision `ElementEquality` makes for a dictionary, a set, `Contains` and `IndexOf`: a record, a
struct, a decimal and a date by value, an anonymous object and a tuple by their members, an array they
hold by reference, a class by its own `Equals` where it or a subclass overrides one and by reference
otherwise, and a value behind an interface or `object` by what it turns out to be. That SHALL hold for
`Join` and `GroupJoin` by their key, `Union`, `Intersect`, `Except` and `Distinct` by their element,
`DistinctBy`, `UnionBy`, `IntersectBy` and `ExceptBy` by their key, and `GroupBy`, `ToLookup` and a
lookup's indexer by their key. A float or a double key SHALL find a NaN equal to itself, and 0 equal to
-0, as .NET does. A null key SHALL match nothing in `Join` and `GroupJoin`, as .NET's join lookup skips
an inner one and finds no group for an outer one. An enum with two members of one value is outside this
requirement, as it is outside every equality the browser asks today, its members two names there (#927).

#### Scenario: A join by a composite key

- **WHEN** `a.Join(b, x => new { x.K }, y => new { y.K }, (x, y) => x.V + y.W)` runs over `a` holding
  `(K: 1, V: "a")` and `(K: 2, V: "b")` and `b` holding `(K: 1, W: "x")`, and the same join by `(x.K, 0)`
- **THEN** both match one pair, `ax`, as in .NET, where the browser matched nothing

#### Scenario: Set operators over anonymous objects and tuples

- **WHEN** `p.Union(q)`, `p.Intersect(q)` and `p.Except(q)` count `{ A = 1 }, { A = 2 }` against
  `{ A = 1 }, { A = 3 }`
- **THEN** they answer 3, 1 and 1, as in .NET, where the browser answered 4, 0 and 2

#### Scenario: A record, a decimal and a date

- **WHEN** `Distinct`, `Union`, `Intersect`, `Except`, `GroupBy` and a join count records, decimals of
  another scale (`1.0m` and `1.00m`) and equal dates
- **THEN** they find the equal ones equal, as in .NET

#### Scenario: An array a key holds

- **WHEN** records, tuples and anonymous objects hold two different arrays of the same items, and the
  same array, as keys and elements
- **THEN** the different arrays are different keys and the same array one key, as in .NET, where
  `Distinct` by `JSON.stringify` and `GroupBy` by `$eq.equals` walked the arrays

#### Scenario: A class that overrides Equals, and its base

- **WHEN** `Distinct`, `Union`, `Intersect`, `Except`, `GroupBy`, a join, `DistinctBy` and a lookup run
  over a class that overrides `Equals` and `GetHashCode`, and over an `Animal[]` of a `Dog` that does
- **THEN** each asks that `Equals`, as in .NET, while a class that overrides nothing is found by
  reference

#### Scenario: A null key in a join

- **WHEN** `Join` and `GroupJoin` pair `(K: null, V: "a")` and `(K: new Point(1, 2), V: "b")` with
  `(K: null, W: "n")` and `(K: new Point(1, 2), W: "y")`, and the same by string keys
- **THEN** they answer `by` and `a0,b1`, as in .NET, where the record key threw ArgumentNullException
  and the string key paired the two nulls

#### Scenario: A NaN key

- **WHEN** `new[] { double.NaN, double.NaN, 0.0, -0.0 }.GroupBy(x => x).Count()` runs
- **THEN** it answers 2, as in .NET, where each NaN was a group of its own

### Requirement: A lookup's Contains asks for a group of that key

`ILookup<TKey, TElement>.Contains(key)` SHALL answer whether the lookup holds a group of that key, comparing keys
as the lookup's indexer and `ToLookup` compare them, by the key type's default comparer: a record, a decimal and a
date by value, a float or a double NaN equal to itself, a class by its own `Equals` where it overrides one, and a
null key a key like any other. The key SHALL be evaluated once, and a null lookup reached through `?.` SHALL answer
null. A receiver typed as the concrete `Lookup<TKey, TElement>`, the class `ToLookup` builds, reached by a cast, an
`as` or a type pattern, SHALL answer its `Contains(key)` and its indexer `lookup[key]` as the interface does. A value of a
class of the app's held as `ILookup<TKey, TElement>` SHALL answer `Count`, `Contains(key)` and the indexer through that
class's own members, an explicit implementation's among them, with the receiver and the key read once each. A LINQ
`Contains` over a lookup's groups, `Enumerable.Contains(lookup, group)`, is outside this requirement: it looks for
a group, as it does over any sequence.

#### Scenario: A key of a string lookup

- **WHEN** browser-side code computes `l = new[] { "a", "b", "a" }.ToLookup(s => s)` and asks `l.Contains("b")` and `l.Contains("z")`
- **THEN** they answer `True` and `False`, as in .NET, where the browser answered `False` for both

#### Scenario: A record key

- **WHEN** browser-side code builds a lookup of `new Point(1, 2)` and `new Point(3, 4)`, a record, by the point itself, and asks it for `new Point(3, 4)` and `new Point(9, 9)`
- **THEN** they answer `True` and `False`, as in .NET: the equal record is found by value

#### Scenario: NaN and null keys

- **WHEN** browser-side code asks a lookup of `double.NaN` and `1.0` for `double.NaN`, and a lookup of `"a"` and `null` for `null`
- **THEN** both answer `True`, as in .NET

#### Scenario: The key runs once

- **WHEN** browser-side code asks a lookup of three groups `l.Contains(K())`, `K` counting its calls and answering the last group's key
- **THEN** it answers `True` and `K` ran once, as in .NET

#### Scenario: Contains on a lookup held as its class

- **WHEN** browser-side code casts `new[] { "a", "b" }.ToLookup(s => s)` to `Lookup<string, string>` and asks it `Contains("b")` and `Contains("z")`
- **THEN** they answer `True` and `False`, as in .NET, where the browser answered `False` for both

#### Scenario: The indexer of a lookup held as its class

- **WHEN** browser-side code casts `new[] { 1, 2, 3 }.ToLookup(x => x % 2 == 0 ? "e" : "o")` to `Lookup<string, int>` and reads `l["o"]` and `l["z"].Count()`
- **THEN** they answer the group `1, 3` and `0`, as in .NET, where the browser threw

#### Scenario: A class of the app's held as the interface

- **WHEN** a class of the app's implements `ILookup<string, int>` with a `Count` of 2, a `Contains` that answers `key == "a"` and an indexer that answers `1, 2` for `"a"`, and browser-side code holding it as the interface reads `held.Count`, `held.Contains("a")`, `held.Contains("z")` and `held["a"]`
- **THEN** they answer `2`, `True`, `False` and `1, 2`, as in .NET, where the browser answered `undefined` for the count and threw for the others

#### Scenario: One method over both

- **WHEN** one browser-side method reads the three members of an `ILookup<string, int>` it is handed, once with what `ToLookup` made and once with a class of the app's
- **THEN** each answers its own, as in .NET

### Requirement: A LINQ query reads its source when it is walked, one element at a time

A deferred LINQ operator SHALL check its arguments when it is called, refusing a null by .NET's
parameter name, and SHALL read nothing else then. Walking its query SHALL read the source one element
at a time, each only after the callback before it returned, so a chain of operators interleaves its
callbacks, a change a callback makes to its source changes what is read next, and a query made before
a change to its source reads the change. An operator that answers SHALL stop at the element that
answers.

#### Scenario: A chain interleaves its callbacks

- **WHEN** `l.Where(x => { log += "w" + x; return x != 2; }).Select(x => { log += "s" + x; return x * 10; }).ToList()` runs over `{ 1, 2, 3 }`
- **THEN** the log is `w1s1w2w3s3`, as .NET's, where every `Where` callback ran before the first `Select`

#### Scenario: An answer stops where it is found

- **WHEN** `l.Select(x => { log += x; return x; }).Any(x => x == 2)` runs over `{ 1, 2, 3 }`
- **THEN** the log is `12`, and `Take(2)` over a projection of `{ 1, 2, 3, 4 }` logs `12`

#### Scenario: A query sees a change made before its walk

- **WHEN** `var q = l.Where(x => x > 0); l.Add(3);` and `q` is walked
- **THEN** it reads `1,2,3`

#### Scenario: A null source is refused when the operator is called

- **WHEN** `none.Where(x => true)` is called on a null list, without walking it
- **THEN** it throws `ArgumentNullException` naming the parameter `source`

#### Scenario: A callback that changes its source

- **WHEN** `string.Join(",", d.Select(kv => { d["b"] = 5; return kv.Value; }))` runs over a dictionary of `a = 1` and `b = 2`
- **THEN** it answers `1,5`, as .NET's, where it answered `1,2`

#### Scenario: A sorted query read after its source changed

- **WHEN** `var q = l.OrderBy(x => x);` over `{ 3, 1 }`, then `l.Add(2)`, and `q` is joined
- **THEN** it answers `1,2,3`, as .NET's, where it answered `1,3`

#### Scenario: A query held in a local

- **WHEN** `var q = l.Select(x => { log += x; return x; });` over `{ 1, 2, 3 }`, then `q.First()`
- **THEN** the log is `1`, as when the query is written in place

#### Scenario: Select's index overload

- **WHEN** `l.Select((x, i) => { log += x; return x; }).Last()` runs over `{ 1, 2, 3 }`
- **THEN** the log is `123`, as .NET's plain iterator runs it, where a projection without the index reads the last element alone

#### Scenario: A callback that changes the list under a terminal operator

- **WHEN** `l.Where(x => { if (x == 1) l.Add(9); return true; }).ToList()` runs over `{ 1, 2, 3 }`
- **THEN** it throws `InvalidOperationException`, .NET's documented contract and what .NET in WebAssembly answers; .NET on a server, whose LINQ is optimized for speed, reads the list by a span and answers 3, and the case is listed with that reason

### Requirement: Sum adds in the type the overload adds

`Enumerable.Sum` SHALL add in the type of the values the overload C# binds adds, the selector's result or the
source's element: an `int` and a `long` in a checked context whatever the context of the call, so the addition
that leaves the type's range throws .NET's `OverflowException` however the elements after it would bring the
total back, a `float` in a double rounded once, a `decimal` as a decimal, and a nullable over its values alone,
0 when it has none. A variable the selector declares, in a pattern or as an `out var`, SHALL be each call's own. A sum of reals SHALL be written as an inline reduce that adds with `+`, with nothing checked.

#### Scenario: A total past an int

- **WHEN** browser-side code computes `new[] { int.MaxValue, 1 }.Sum()`, or the same inside `unchecked`
- **THEN** it throws `OverflowException` with .NET's message, where the browser answered 2147483648

#### Scenario: A running total that leaves the range and comes back

- **WHEN** browser-side code computes `new[] { int.MaxValue, 1, -1 }.Sum()` or `new[] { long.MaxValue, 1L, -1L }.Sum()`
- **THEN** it throws `OverflowException`, as .NET does

#### Scenario: A selector that widens

- **WHEN** browser-side code computes `new[] { int.MaxValue, int.MaxValue, int.MaxValue }.Sum(x => (long)x)`
- **THEN** it is 6442450941, as in .NET

#### Scenario: A nullable with a null in it

- **WHEN** browser-side code computes `new long?[] { 1L, null, 2L }.Sum()` and `new decimal?[] { 1.5m, null, 2m }.Sum()`
- **THEN** they are 3 and 3.5, as in .NET, where the browser threw a TypeError

#### Scenario: A selector that declares a variable

- **WHEN** browser-side code computes `new[] { "1", "x", "3" }.Sum(s => int.TryParse(s, out var n) ? n : 100)`
- **THEN** it is 104, as in .NET, where the browser threw

### Requirement: OfType keeps what is accepts, and Cast reads an element as a cast does

`source.OfType<T>()` SHALL keep exactly the elements `x is T` accepts, asked through the same type test, and SHALL hand
each one on as a `T`: a member of an enum or a float held in a box SHALL leave it. Where the source's element type says
the answer, it SHALL be the answer: a value type is no other type than its own, and a type C# converts to `T` in no way
holds none. A source that is a sequence of two types SHALL answer nothing, since .NET walks its enumerator of `object`.
An element type or a `T` that names a type parameter SHALL answer nothing: the element SHALL be asked, and a
`T` that is one SHALL be refused with EQ2016. `source.Cast<T>()` SHALL hand each
element on as `(T)(object)x` reads it, and SHALL refuse one that cast refuses. `OfType` of an enum or a float over a
sequence that names no element type SHALL fail the build with EQ1004, since nothing says whether its elements are boxed, and
`OfType` of a type the browser has no test for, over elements whose type does not answer, SHALL fail it with EQ2004, as `x is T`
does.
`Enum.GetValues(typeof(Tone))` SHALL be read as a sequence of boxed members. Over an array of an integer or of an enum,
that one included, `OfType` and `Cast` of an integer of the same width, signed or not, or of an enum over one, SHALL hand
every element on, as .NET does, and `OfType` of one over an interface, which may hold an array or a list, SHALL fail the
build. So SHALL `OfType` where each element is itself an array, or an interface an array implements, and `T` is one of
such another number, at any depth. A source that is null SHALL be refused by the call of `OfType`, whatever the types.

#### Scenario: A long among ints

- **WHEN** browser-side code runs `OfType<long>()` over `new object[] { 1L, 2, "x", 3L }`
- **THEN** it keeps `1` and `3`, as in .NET; it kept `2`

#### Scenario: An exception

- **WHEN** browser-side code runs `OfType<InvalidOperationException>()` over an `object[]` that holds one, an `ArgumentException` and a string
- **THEN** it keeps the one, as in .NET; it threw a ReferenceError

#### Scenario: A member leaves its box

- **WHEN** browser-side code runs `OfType<Tone>().First() == Tone.Cool` and `Cast<Tone>().First() == Tone.Cool` over `new object[] { Tone.Cool }`
- **THEN** both are true, as in .NET

#### Scenario: A list of ints holds no double

- **WHEN** browser-side code runs `OfType<double>()` over a `List<int>`
- **THEN** it is empty, as in .NET

#### Scenario: The numbers of an enum

- **WHEN** browser-side code writes `string.Join(",", Enum.GetValues<Tone>().Cast<int>())`, or the same over `Enum.GetValues(typeof(Tone))`
- **THEN** it is `0,1`, as in .NET; it was `warm,cool`

#### Scenario: A sequence with no element type

- **WHEN** browser-side code runs `OfType<Tone>()` over a `System.Collections.IEnumerable`
- **THEN** the build fails with EQ1004

#### Scenario: A type with no test

- **WHEN** browser-side code runs `OfType<Guid>()` over an `object[]`
- **THEN** the build fails with EQ2004, as `o is Guid` over an `object` does

#### Scenario: An array of an enum

- **WHEN** browser-side code runs `OfType<int>()` over a `Tone[]` and over a `List<Tone>`
- **THEN** the first keeps every member as its number and the second none, as in .NET

#### Scenario: An array of ints

- **WHEN** browser-side code runs `OfType<Tone>()` over `new[] { 1, 0 }` and `OfType<uint>()` over `new[] { -1 }`
- **THEN** the first keeps `Cool` and `Warm` and the second `4294967295`, as in .NET

#### Scenario: Arrays asked for as sequences of another number

- **WHEN** browser-side code runs `OfType<IEnumerable<uint>>()` over a `List<int[]>`, or `OfType<uint[][]>()` over a `List<int[][]>`
- **THEN** the build fails with EQ1004, since .NET keeps every array and the browser may hold the numbers another way

#### Scenario: A sequence of two types

- **WHEN** browser-side code runs `OfType<Group>()` over `match.Groups`, a sequence of groups and of pairs of a name and a group
- **THEN** it keeps every group, as in .NET, whichever of the two the assembly names first

#### Scenario: A null array

- **WHEN** browser-side code calls `OfType<int>()` or `OfType<Perm>()` on an `int[]` that is null
- **THEN** the call throws an ArgumentNullException, as in .NET, before anything is walked

#### Scenario: Texts asked for as chars

- **WHEN** browser-side code runs `OfType<char>()` over a `List<string>` that holds `"a"`
- **THEN** it is empty, as in .NET

#### Scenario: Elements of a type parameter

- **WHEN** a generic method runs `items.OfType<int>()` over an `IEnumerable<T>` handed two ints
- **THEN** it keeps both, as in .NET, and `OfType<T>()` over a `List<int>` fails the build with EQ2016

### Requirement: An ordering reads each key once, in .NET's order

`OrderBy`, `OrderByDescending`, `ThenBy`, `ThenByDescending`, `Order` and `OrderDescending`, and a query's `orderby`, SHALL
read each key once an element, every element's first key before any element's second, when the ordering is walked, over
the source as it is then. The order SHALL be stable. `First` and `Last` of an ordering SHALL read only what .NET reads to
find them, `Count()` no key, and `Any()` no key where the source says how many it holds. What `Skip` and `Take` leave of an
ordering SHALL count and find its first as .NET does. `MinBy` and `MaxBy` SHALL read each key once, in the source's order.

#### Scenario: Two keys

- **WHEN** `new[] { 3, 1, 2 }.OrderBy(a).ThenBy(b)` is walked and each selector logs what it reads
- **THEN** the log is `a3 a1 a2 b3 b1 b2`

#### Scenario: The first of an ordering

- **WHEN** `First()` is asked of it
- **THEN** the log is `a3 b3 a1 b1 a2`: the second key of an element whose first is not the least is not read

### Requirement: A key orders as its type does, or by the comparer handed

The key of an ordering, of a `MinBy` and of a `MaxBy` SHALL compare by its type's order, the one `Max` and a sorted
collection take: text in the current culture, a decimal and a date by value, an enum by its members' values, a NaN before
every number, null first, a tuple by its items in turn, and a type of the app's by the `CompareTo` it wrote. A comparer
handed to the call SHALL be the one that compares, and null SHALL stand for the default. A key .NET cannot compare SHALL
throw once two different ones are compared, a list held as itself, as an `object` or as an interface included, and one
object beside itself or a null SHALL be answered, as .NET answers both before it asks either; a struct is boxed at each
comparison, and SHALL throw beside itself too. A key whose type has no faithful order in
the browser SHALL fail the build with EQ1004, and so SHALL a `MinBy` or a `MaxBy` over a type parameter that says neither
`class` nor `struct`, whose answer for no element the browser cannot tell. A key held as `object`, as an `Enum`, as an
interface or as a class with no order of its own SHALL compare by what its value shows it is, a tuple's items included: an
object SHALL be asked only where its class is an `IComparable`, an `IComparable<T>` alone or a method of that name being
none, and where the first of two is not one the second SHALL be asked and its answer turned round. A char held so, and an
enum's member inside a tuple held so, are texts in the browser and SHALL compare as such.

#### Scenario: Names

- **WHEN** `new[] { "b", "B", "a", "C" }.Order()` is joined
- **THEN** it is `a,b,B,C`, where by code unit it is `B,C,a,b`

#### Scenario: An enum

- **WHEN** rows are ordered by an enum declared `Low, High, Average`
- **THEN** `High` comes before `Average`

#### Scenario: One object at every row

- **WHEN** rows are ordered by a class with no order of its own, which each of them holds one instance of, and then by a number
- **THEN** they come in the order of the number, and nothing throws

#### Scenario: A comparer

- **WHEN** `new[] { 1, 2, 3 }.OrderBy(x => x, Comparer<int>.Create((a, b) => b - a))` is joined
- **THEN** it is `3,2,1`

### Requirement: An ordering is a value that ThenBy refines

An ordering held in a local, a field or a parameter SHALL keep the keys it was ordered by: a `ThenBy` of it SHALL refine
that ordering, and SHALL leave the one held as it was.

#### Scenario: One held in a local

- **WHEN** `var held = rows.OrderBy(r => r.N % 2);` over 1 to 4, and `held.ThenByDescending(r => r.N)` is walked
- **THEN** the rows are `4,2,3,1`, and `held` is still `2,4,1,3`

### Requirement: A loop walks what the enumerator C# binds answers

A `foreach` SHALL walk what the `GetEnumerator()` C# binds answers and an `await foreach` what the `GetAsyncEnumerator()` it binds answers: the
type's own, the interface's or an extension's, a classic one or an extension block's, over a class, a struct or an interface, whether the item
is taken whole, converted or taken apart. An enumerator the app writes SHALL be walked by its `MoveNext` or `MoveNextAsync` and its `Current`, and
disposed once when the walk ends, however it ends, where C# disposes it, each the member C# binds where one hides another. A `foreach` disposes an
enumerator that is an `IDisposable`, whatever its type says, and a `ref struct` with a `Dispose()`. An `await foreach` disposes one whose type
has a `DisposeAsync()` C# can call. Any other SHALL be left as it is, a method of that name included. The method SHALL be handed what C# hands
for the parameters a loop gives nothing for. It SHALL run on the variable the loop walks where C# runs it there, so a struct that writes itself
in it changes and nothing it was copied to does, and the loop SHALL step a struct enumerator of its own, whatever else keeps the one the
method answered. A class that implements `IAsyncEnumerable<T>` SHALL be walked so held as the interface too. A loop
through an extension of a package that carries no source, or through an enumerator whose `MoveNextAsync` or `DisposeAsync` answers no task,
SHALL fail the build with EQ2004 at what it walks. A type that implements `IAsyncEnumerable<T>` or `IAsyncEnumerator<T>` over two types SHALL fail
it with EQ1007.

#### Scenario: An extension's GetEnumerator

- **WHEN** `foreach (var card in new Deck()) sum += card;` runs over a `Deck` with no `GetEnumerator` of its own and a `static IEnumerator<int> GetEnumerator(this Deck deck)` that yields 0, 1 and 2
- **THEN** `sum` is `3`, as in .NET, where the page threw

#### Scenario: An enumerator the app wrote

- **WHEN** an `await foreach` over a class whose `GetAsyncEnumerator()` answers a cursor of the app's leaves at the first item
- **THEN** the cursor's `DisposeAsync` has run once when the loop is left, as in .NET

#### Scenario: An enumerator C# does not dispose

- **WHEN** a `foreach` walks a cursor of a class with a public `Dispose()` that is no `IDisposable`, and an `await foreach` one whose `DisposeAsync()` is private
- **THEN** neither method has run when the loops end, as in .NET

#### Scenario: Two on one class

- **WHEN** a class has a public `GetAsyncEnumerator()` that yields 1 and an explicit `IAsyncEnumerable<int>.GetAsyncEnumerator` that yields 2
- **THEN** a loop over the class has 1 and one over the interface has 2, as in .NET

#### Scenario: A token the loop gives nothing for

- **WHEN** an `await foreach` walks, as the interface, a class whose explicit `GetAsyncEnumerator(CancellationToken token)` declares no default and asks `token.ThrowIfCancellationRequested()`
- **THEN** it is handed a token that never cancels, as in .NET

#### Scenario: A struct enumerator something else keeps

- **WHEN** two loops walk one object whose `GetEnumerator()` answers a struct cursor held in a field
- **THEN** each starts where the field stands, as in .NET

#### Scenario: An enumerator whose step hides its base's

- **WHEN** a cursor declares `new ValueTask<bool> MoveNextAsync()` over its base's
- **THEN** the loop steps it by its own, as C# binds it

#### Scenario: An enumerator that answers no task

- **WHEN** `MoveNextAsync()` answers a type of the app's that has a `GetAwaiter()`
- **THEN** the build fails with one EQ2004 at what the loop walks

### Requirement: An async iterator hands each item to its loop

A method or a local function that is `async` and yields SHALL answer a sequence an `await foreach` walks: its body SHALL run when a loop asks for the
first item, up to each `yield return` as the next one is asked for, and end at its `yield break`. One that never ends SHALL build, and be read
until its loop leaves it. A loop that leaves, by a `break`, a `return` or an exception, SHALL run the body's `finally` blocks and close the loops
its `yield return` stands in before what is after it, and what one of them throws SHALL reach a loop left by a `break` or a `return`. What the body throws SHALL reach the loop after the items before it. Each loop SHALL run the body from the start, over the arguments
the call was handed, an extension block's receiver and a struct held as a `T` among them, and, in a struct, over what `this` was when it was called. A task it yields SHALL be handed on and not waited for. An
operator of `System.Linq.AsyncEnumerable` SHALL fail the build with EQ2004.

#### Scenario: Each item as it comes

- **WHEN** an iterator logs before each `yield return` and its loop logs each item it has
- **THEN** the two logs alternate, as in .NET

#### Scenario: One that never ends

- **WHEN** `await foreach (var t in Endless()) { if (t == 2) break; }` runs over `try { for (var i = 0; ; i++) { await Task.Yield(); yield return i; } } finally { … }`
- **THEN** the loop ends at 2, and the `finally` has run when it does, as in .NET

#### Scenario: What closing a loop of the body throws

- **WHEN** an async iterator yields inside a `foreach` whose enumerator's `Dispose` throws, and its loop leaves with a `break`
- **THEN** the exception leaves the loop, as in .NET

#### Scenario: Two loops over one sequence

- **WHEN** `var down = Down(2);` is walked twice, over `while (n > 0) { await Task.Yield(); yield return n--; }`
- **THEN** each loop has 2 and 1, as in .NET

#### Scenario: A struct that writes itself after the call

- **WHEN** a member of a struct at 1 runs `var seen = Seen(); At = 2; return seen;`, over an `async` iterator that yields `At`
- **THEN** the loop has 1, as in .NET, and so does a task its `async` method answers

#### Scenario: A task it yields

- **WHEN** an async iterator of `Task<int>` yields a task that failed
- **THEN** the loop has the task, and its exception is thrown where the loop awaits it, as in .NET

#### Scenario: An operator over an async sequence

- **WHEN** a page writes `Ticks(4).Where(x => x > 1)` over an async iterator
- **THEN** the build fails with EQ2004 at the call, where it went out as the operator of a list
