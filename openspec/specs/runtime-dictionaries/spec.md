# runtime-dictionaries Specification

## Purpose
What a C# `Dictionary`, `IDictionary` or `IReadOnlyDictionary` answers on the web: the order it
enumerates in, the type of its keys, how a key compares, what its members answer, and how it
crosses the JSON wire.

## Requirements

### Requirement: A dictionary enumerates by slot, as .NET's does

A dictionary SHALL enumerate its keys, its values and its pairs in slot order: in insertion order
while nothing is removed, with a removed entry's slot the next one an insertion takes (the last
slot freed is the first reused), and a copy SHALL enumerate compacted, in the order of the
dictionary it copies.

#### Scenario: Integer keys keep insertion order

- **WHEN** `d[3] = 30; d[1] = 10;` runs on a new `Dictionary<int, int>`
- **THEN** `string.Join(",", d.Keys)` answers "3,1" and `string.Join(",", d.Values)` answers "30,10", as in .NET

#### Scenario: String keys that look like integers keep insertion order

- **WHEN** `d["2"] = 2; d["1"] = 1;` runs on a new `Dictionary<string, int>`
- **THEN** its keys enumerate "2,1", as in .NET

#### Scenario: An insertion reuses the slot a removal freed

- **WHEN** a dictionary holding `a`, `b` and `c` removes `a` and then adds `d`
- **THEN** its keys enumerate "d,b,c", as in .NET

#### Scenario: The last slot freed is the first reused

- **WHEN** a dictionary holding `a`, `b` and `c` removes `b`, then `a`, and then adds `x` and `y`
- **THEN** its keys enumerate "x,y,c", and when it removes `a` before `b` they enumerate "y,x,c", as in .NET

#### Scenario: A copy enumerates compacted

- **WHEN** a dictionary holding `a`, `b` and `c` removes `a`, is copied with `new Dictionary<string, int>(d)`, and the copy adds `a`
- **THEN** the copy's keys enumerate "b,c,a", as in .NET

### Requirement: A key keeps its own type

A key SHALL come back from `Keys`, from a pair and from a deconstruction in the type the dictionary
declares: a number for a numeric key, a `long` as a long, a char as a char.

#### Scenario: Numeric keys add as numbers

- **WHEN** a `Dictionary<int, int>` holding keys 3 and 1 sums `foreach (var k in d.Keys) total += k`
- **THEN** the total is 4, not a concatenation

### Requirement: A key compares as .NET's default comparer compares it

Two keys SHALL be the same key when .NET's default equality comparer for the key type says so: by
value for a record, a struct, a tuple, a decimal, a date and a class that overrides `Equals`, by
reference for a class that does not, and by value for a number (NaN equal to NaN), a string, a char,
a bool, a long, an enum and a `Guid`. A key whose type does not decide (`object`, an interface, a
type parameter) SHALL compare as the value it holds compares. A tuple key SHALL compare each element
by its own type's rule, an array element by reference. The rule SHALL be the one a set's elements and
a list's searches take for the same type.

#### Scenario: A date key

- **WHEN** a `Dictionary<DateTime, int>` sets `d[new DateTime(2026, 1, 1)] = 1` and reads `d[new DateTime(2026, 1, 1)]`
- **THEN** it answers 1, as in .NET

#### Scenario: A record under object

- **WHEN** a `Dictionary<object, int>` sets `d[new Point(1, 2)] = 1` and then `d[new Point(1, 2)] = 2`
- **THEN** it holds one key, whose value is 2, as in .NET

#### Scenario: A char key

- **WHEN** a `Dictionary<char, int>` sets two keys and a `foreach` walks its pairs
- **THEN** the walk visits both in insertion order, as in .NET, where the plain path threw

#### Scenario: A tuple key holding an array

- **WHEN** a `Dictionary<(int[], int), int>` keyed by `(a, 1)` is asked whether it contains `(new[] { 1 }, 1)`
- **THEN** it answers false, as in .NET, where comparing the array element by element found it

### Requirement: A dictionary's members answer as .NET's

`Count`, `ContainsKey`, `TryGetValue`, `TryAdd`, `ContainsValue`, `Remove`, `Keys.Contains` and
`Keys.Count` SHALL answer as .NET's `Dictionary` answers them, and a sorted dictionary's `Keys.Contains`
as .NET's `SortedDictionary` answers it. A sorted dictionary's and a sorted list's
`TryAdd`, which C# binds to `CollectionExtensions`' extension, SHALL be the runtime class's, through the
extension's static form too. A lookup or a `TryAdd` SHALL be the dictionary's only when the call binds to the
framework's own member, a dictionary's or `CollectionExtensions`': an extension of the app's own under one of
those names SHALL stay the app's call, whatever namespace it is declared in.

#### Scenario: TryAdd keeps a present key's value

- **WHEN** a dictionary holding `a` = 1 calls `TryAdd("a", 2)` and `TryAdd("b", 3)`
- **THEN** the calls answer false and true, `d["a"]` is still 1, and `Count` is 2

#### Scenario: A lookup through the keys

- **WHEN** a dictionary holding key 3 answers `d.Keys.Contains(3)` and `d.Keys.Count`
- **THEN** they answer true and the dictionary's count

#### Scenario: A lookup through a sorted dictionary's keys

- **WHEN** a `SortedDictionary<string, int>` holding `b` hands out `var ks = d.Keys`, gains `a`, and asks `ks.Contains("a")` and `ks.Contains("z")`
- **THEN** they answer true and false, as in .NET; the build refused the call with EQ2004

#### Scenario: TryAdd on a sorted dictionary

- **WHEN** browser-side code calls `d.TryAdd(k, 9)` on a `SortedDictionary<int, int>` holding `k`
- **THEN** it answers false and the walk over the keys goes on, as in .NET; the browser threw a ReferenceError, `CollectionExtensions is not defined`

#### Scenario: An extension of the app's own

- **WHEN** a component calls `s.TryAdd("a", 1)` on a `SortedDictionary<string, int>`, and its own static class `Ledger` declares `TryAdd(this SortedDictionary<string, int>, string, int)`
- **THEN** the lowering is `Ledger.tryAdd(s, 'a', 1)`, the call C# binds; it was the runtime class's

#### Scenario: An extension of the app's own in the collections' namespace

- **WHEN** the app declares the same `Ledger` inside `namespace System.Collections.Generic`, and a component calls `s.TryAdd("a", 1)` and `s.GetValueOrDefault("a")` on a `SortedDictionary<string, int>`
- **THEN** the lowerings are `Ledger.tryAdd(s, 'a', 1)` and `Ledger.getValueOrDefault(s, 'a')`; the namespace alone took them for the runtime class's

### Requirement: ToDictionary builds the same dictionary

`Enumerable.ToDictionary` SHALL build the same dictionary as a constructed one, keyed as the key
type's default comparer keys it, in the order of its source.

#### Scenario: Integer keys from a source

- **WHEN** `new[] { 3, 1, 2 }.ToDictionary(x => x, x => x * 10)` is computed
- **THEN** its keys enumerate "3,1,2", as in .NET

#### Scenario: A key a plain object could not hold

- **WHEN** a source is keyed by a `DateTime` with `ToDictionary`
- **THEN** it builds and reads by date, where it was refused

### Requirement: A dictionary crosses the wire as its class

A dictionary held in server-rendered state, answered by a Server Action or published on a server
topic SHALL arrive as the dictionary class, its keys in their type, enumerating in the order the
server enumerated it, and a dictionary sent to the server as a Server Action argument SHALL arrive
enumerating in the order the browser enumerated it. Both directions SHALL write it as a JSON array
of `[key, value]` pairs, each key and each value written as a value of its type is written.

#### Scenario: A state field with integer keys

- **WHEN** a `Dictionary<int, string>` field holding the keys 3, then 1 arrives in server-rendered state
- **THEN** it hydrates into the dictionary class, `ContainsKey(3)` answers true, its keys are numbers, and they enumerate "3,1", as in .NET

#### Scenario: Keys that look like integers

- **WHEN** a Server Action answers a `Dictionary<string, int>` holding the keys "b", then "3"
- **THEN** the browser's dictionary enumerates "b,3", as in .NET

#### Scenario: A dictionary argument

- **WHEN** a dictionary holding the keys 3, then 1 is sent as a Server Action argument
- **THEN** it serializes as `[[3,…],[1,…]]`, and the server's dictionary enumerates "3,1"

#### Scenario: A key of a type JSON has no number for

- **WHEN** a `Dictionary<long, string>` keyed by 9007199254740993 crosses in either direction
- **THEN** the key is written as its text, "9007199254740993", and arrives as that long

#### Scenario: A dictionary behind a member typed as its interface

- **WHEN** a member declared `IReadOnlyDictionary<int, string>` holds a `FrozenDictionary`
- **THEN** it crosses as its pairs, in the order .NET enumerates it, and hydrates into the dictionary class

#### Scenario: A NaN key

- **WHEN** a `Dictionary<double, string>` keyed by `double.NaN` crosses in either direction
- **THEN** the key is written as its text, "NaN", and arrives as NaN

### Requirement: A change while the pairs are walked answers as .NET's

A dictionary SHALL end a walk over its pairs with an InvalidOperationException when a new key is added
during it, and SHALL let an overwrite, a removal and `Clear` run on. A sorted dictionary and a sorted
list SHALL end a walk over their pairs, their keys or their values on any change, with System.Collections'
words, "Collection was modified after the enumerator was instantiated.", at the step after it, the step
after the last element included. A change SHALL be what .NET counts as one: an addition, an overwrite, a
removal and `Clear`; for a sorted dictionary that holds anything, also a `Remove` of a key it does not hold
and an `Add` of a key it holds, which its red-black tree counts before it answers; for a sorted list,
neither. A `TryAdd` of a key either holds SHALL be no change, and so SHALL a `Remove(key, out value)` of a
key a sorted dictionary does not hold, which reaches it through `CollectionExtensions`, which asks for the
key before it removes it.

#### Scenario: A key added while walking

- **WHEN** a `foreach` over a `Dictionary<int, int>` adds a key on each step
- **THEN** the walk ends with an InvalidOperationException, as in .NET

#### Scenario: A removal while walking

- **WHEN** a `foreach` over a `Dictionary<int, int>` removes the key it is on
- **THEN** the walk goes on over the rest, as in .NET

#### Scenario: A key added while a sorted dictionary's keys are walked

- **WHEN** browser-side code runs `foreach (var k in d.Keys) d[k + 10] = 0;` over a `SortedDictionary<int, int>` holding 1 and 2
- **THEN** it throws "Collection was modified after the enumerator was instantiated." after the first key, as in .NET; the browser walked a copy and saw both keys

#### Scenario: A removal that finds nothing

- **WHEN** browser-side code calls `Remove(42)` at each step of a walk over the keys of a `SortedDictionary<int, int>` and of a `SortedList<int, int>`, each holding 1 and 2
- **THEN** the sorted dictionary's walk ends after the first key and the sorted list's sees both, as in .NET

#### Scenario: A removal with an out that finds nothing

- **WHEN** browser-side code calls `d.Remove(42, out _)` at each step of a walk over the keys of a `SortedDictionary<int, int>` holding 1 and 2
- **THEN** the walk sees both keys, as in .NET; it ended after the first

### Requirement: Add refuses a key already there

A dictionary's `Add`, a collection initializer and the constructor that copies pairs SHALL refuse a key
the dictionary already holds with .NET's `ArgumentException` message for the collection: a `Dictionary`
names the key, a `SortedDictionary` the pair it was handed, and a `SortedList` the key and its
parameter. The indexer's write, an object initializer's `[key] = value` and `TryAdd` SHALL replace or
decline as they do in .NET.

#### Scenario: Add twice

- **WHEN** browser-side code adds `"a"` to a `Dictionary<string, int>` twice, and builds
  `new Dictionary<string, int> { ["a"] = 1, ["a"] = 2 }`
- **THEN** the second `Add` throws "An item with the same key has already been added. Key: a", and the
  object initializer holds `2`, as in .NET

### Requirement: A pair built by the app is the pair a dictionary yields

`new KeyValuePair<K, V>(key, value)`, `KeyValuePair.Create(key, value)` and the parameterless
constructor SHALL build the pair a dictionary yields, which reads `Key` and `Value` and deconstructs
into both, and `default(KeyValuePair<K, V>)` SHALL be the pair of the two defaults.

#### Scenario: A pair by hand

- **WHEN** browser-side code builds `new KeyValuePair<int, string>(value: "c", key: 3)` and asks a
  dictionary holding `[1] = "a"` whether it `Contains(new KeyValuePair<int, string>(1, "a"))`
- **THEN** the pair reads `3` and `"c"`, and the dictionary answers true, as in .NET

### Requirement: A comparer that asks for the default builds the dictionary

A `Dictionary`, a `SortedDictionary` or a `SortedList` constructed with a comparer that asks for
nothing the browser does not already do (`null`, `EqualityComparer<T>.Default`,
`Comparer<T>.Default`, or `StringComparer.Ordinal`) SHALL build, and SHALL answer as .NET's does:
its entries, its lookups, a copy of the dictionary or pairs it was handed, and, for a sorted one, the
order its comparer asks for, which is the code-unit order for `StringComparer.Ordinal` and the key
type's own for the default. A comparer that changes equality or order beyond that SHALL fail the
build once, with EQ2007, and never become the dictionary's seed.

#### Scenario: An ordinal dictionary with an indexer initializer

- **WHEN** a component builds `Dictionary<string, int> d = new(StringComparer.Ordinal) { ["b"] = 1, ["a"] = 2 }`
- **THEN** the build succeeds, the keys enumerate `b, a`, `d["a"]` is 2 and `d.ContainsKey("A")` is false

#### Scenario: A sorted dictionary with the ordinal comparer

- **WHEN** a component builds a `SortedDictionary<string, int>` with `StringComparer.Ordinal` and the
  keys `b`, `B` and `a`
- **THEN** the keys enumerate `B, a, b`

#### Scenario: A comparer that changes equality

- **WHEN** a component builds `new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)`
- **THEN** the build fails with EQ2007, and with no other error for the same construction

### Requirement: A dictionary's keys and values are live views

`Keys` and `Values` of a dictionary, a sorted dictionary and a sorted list SHALL read the collection when
they are read, as .NET's do, hand back each element as it is, a delegate included, and answer
`IsReadOnly` true. A key added while a dictionary's are walked SHALL end the walk with .NET's
InvalidOperationException. A change asked of a view SHALL be refused with .NET's NotSupportedException:
in a dictionary's words for a dictionary's and a sorted dictionary's views ("Mutating a key collection
derived from a dictionary is not allowed.", and a value collection's likewise); for a sorted list's, a
call (`Add`, `Remove`, `Clear`) and a value written through `Values[i]` in its nested types' words ("This
operation is not supported on SortedList nested types because they require modifying the original
SortedList."), and a key written through `Keys[i]` in a dictionary's. A `Remove` SHALL be refused whether
or not the view holds the value.

#### Scenario: A view read after a change

- **WHEN** `var ks = d.Keys; d["z"] = 2;` runs on a dictionary holding `a`, and `ks` is read
- **THEN** it holds `a` and `z`, as in .NET

#### Scenario: A key added during the walk

- **WHEN** `foreach (var k in d.Keys) d["z"] = 2;` runs
- **THEN** it throws "Collection was modified; enumeration operation may not execute.", as .NET does

#### Scenario: A sorted dictionary's view read after a change

- **WHEN** `var ks = d.Keys; d[1] = 1;` runs on a `SortedDictionary<int, int>` holding 2, and `ks` is read
- **THEN** its count is 2 and it holds 1 and 2, as in .NET; the browser's copy held 2 alone

#### Scenario: A change asked of a sorted list's keys

- **WHEN** browser-side code calls `d.Keys.Add(2)` and writes `d.Keys[0] = 3` on a `SortedList<int, int>`
- **THEN** each throws a NotSupportedException, the first in the nested types' words and the second in a dictionary's, as in .NET

#### Scenario: A removal of a key a view does not hold

- **WHEN** browser-side code calls `keys.Remove("z")` through an `ICollection<string>` holding a dictionary's keys, `z` not among them
- **THEN** it throws "Mutating a key collection derived from a dictionary is not allowed.", as .NET does; it answered false

### Requirement: A dictionary keeps .NET's capacity

`EnsureCapacity` SHALL answer the prime .NET settles on, a capacity constructor and a copy SHALL size
the dictionary as .NET's do, a copy for the count it copies, and `TrimExcess` SHALL pack the entries
and empty the free list where the prime it asks for is smaller than the capacity there is.

#### Scenario: EnsureCapacity

- **WHEN** `new Dictionary<string, int>().EnsureCapacity(10)` is computed
- **THEN** it is 11, as in .NET

#### Scenario: A copy

- **WHEN** a dictionary of eight entries is copied and the copy's `EnsureCapacity(0)` is computed
- **THEN** it is 11, as in .NET, where the copy grew to 17

#### Scenario: TrimExcess

- **WHEN** five keys are added, two removed, `TrimExcess()` called and a key added
- **THEN** the keys enumerate with the new one last, as in .NET, where it took a freed slot

### Requirement: An empty collection expression builds the dictionary its target names

A collection expression whose target is a `Dictionary`, a `SortedDictionary` or a `SortedList` SHALL build on
the web the runtime's class `new()` builds for that type, wherever it is written: a local, a field, a
property's initializer, an object initializer's member, an argument, a return and a branch of a conditional.
The capacity `with(…)` hands the constructor SHALL size a `Dictionary` as `new(capacity)` sizes it, and a sorted
one SHALL drop it as its construction does. An element, which only an `Add` of the app's own can add to one of
these types, SHALL fail the build with EQ1004.

#### Scenario: The empty dictionary the IDE suggests

- **WHEN** browser-side code runs `Dictionary<string, int> d = []; d["a"] = 1; return d.Count;`
- **THEN** it answers 1, as in .NET, where the write threw `map.set is not a function`

#### Scenario: A capacity handed by with

- **WHEN** browser-side code runs `Dictionary<string, int> d = [with(10)]; return d.EnsureCapacity(0);`
- **THEN** it answers 11, as in .NET

#### Scenario: A sorted dictionary started empty

- **WHEN** browser-side code runs `SortedDictionary<string, int> d = []; d["b"] = 1; d["a"] = 2;` and joins its keys
- **THEN** they read "a,b", as in .NET

#### Scenario: An element an extension adds

- **WHEN** an app declares `Add(this Dictionary<string, int>, KeyValuePair<string, int>)` and writes `Dictionary<string, int> d = [new("a", 1)];` in code that crosses
- **THEN** the build fails with EQ1004

### Requirement: A key named like what every object inherits is a key like any other

A dictionary SHALL store, find, count, enumerate and remove the keys `__proto__`, `constructor`, `toString`,
`hasOwnProperty` and `valueOf` as it does any other key, through every form that builds one: `new()`, both
initializers, a copy of a dictionary or of pairs, `ToDictionary`, `GroupBy(…).ToDictionary`, a member's
initializer, a collection expression, and the sorted ones.

#### Scenario: A key that a plain object would hand to its prototype

- **WHEN** browser-side code writes `d["__proto__"] = 1` on a `Dictionary<string, int>` and reads `d.Count`, `d["__proto__"]` and `d.ContainsKey("toString")`
- **THEN** they answer 1, 1 and false, as in .NET

#### Scenario: A diff of lines of inherited names

- **WHEN** the code diff engine compares `__proto__`, `constructor`, `toString` with `__proto__`, `valueOf`, `toString`
- **THEN** the web marks only the middle line changed, as .NET does

### Requirement: A refused key is written as its type writes it

The words a dictionary refuses a key with, one already there and one that is not, SHALL hold the key as .NET's `ToString` writes it
in the culture in force, whatever the browser holds it as: an enum by its member's name, a tuple between parentheses with each
element so written, a number and a date in the culture. The value a `SortedDictionary` names beside the key SHALL be written so
too. This SHALL hold for a dictionary built by a construction, an initializer or `ToDictionary`, and for one that crossed from the
server.

#### Scenario: A tuple's key

- **WHEN** browser-side code adds `(1, 2)` twice to a `Dictionary<(int, int), int>`
- **THEN** the second `Add` throws "An item with the same key has already been added. Key: (1, 2)", as in .NET

#### Scenario: An enum's key that is not there

- **WHEN** browser-side code reads `Hue.DeepBlue` from an empty `Dictionary<Hue, int>`
- **THEN** it throws "The given key 'DeepBlue' was not present in the dictionary.", as in .NET

#### Scenario: A sorted dictionary's pair

- **WHEN** browser-side code adds `(1, 2)` with the value `(1, 2)` twice to a `SortedDictionary<(int, int), (int, int)>`
- **THEN** the second `Add` names `[(1, 2), (1, 2)]`, as in .NET

#### Scenario: Another culture

- **WHEN** the page is in Portuguese and a `Dictionary<double, int>` built by `ToDictionary` is handed `0.1` twice
- **THEN** the message ends in `Key: 0,1`, as in .NET

### Requirement: A dictionary read through its interface answers by what it holds

Every member of `IReadOnlyDictionary<K, V>` and `IDictionary<K, V>`, and every extension .NET writes over them
(`GetValueOrDefault`, `TryAdd`, `Remove(key, out value)`), SHALL be answered by what the interface holds. A class of the app's own
SHALL be asked by its own members, the ones .NET asks, as many times and in the same order. A dictionary of .NET's SHALL answer as
its own class does. The same SHALL hold for an interface of the app's that derives from one of the two, for a type parameter held to
one, and for an extension called on the app's class itself.

#### Scenario: An app's own dictionary behind IReadOnlyDictionary

- **WHEN** browser-side code reads `m["a"]`, `m.ContainsKey("z")`, `m.Count` and `m.TryGetValue("a", out var n)` over
  `IReadOnlyDictionary<string, int> m` holding a class of the app's
- **THEN** each answers what the class's own member answers, as in .NET, where each threw or answered `undefined`

#### Scenario: What a lookup with a default asks

- **WHEN** `m.GetValueOrDefault("z", 5)` runs over an app's class
- **THEN** its `TryGetValue` is asked once and `ContainsKey` never, and the answer is 5, as in .NET

#### Scenario: A write through IDictionary

- **WHEN** `m["a"] = 1; m["a"] += 2; m.TryAdd("a", 9); m.Remove("a", out var gone);` runs over an app's class
- **THEN** its members are asked in .NET's order, and `gone` is 3

#### Scenario: .NET's dictionary behind the interface

- **WHEN** the same code runs over a `Dictionary`, a `SortedDictionary` or a `SortedList`
- **THEN** it answers what .NET answers, a key not held and a null key included

#### Scenario: A type parameter held to the interface

- **WHEN** `static int Sum<T>(T prices, string key) where T : IReadOnlyDictionary<string, int> => prices[key] + prices.Count;` is
  called with a class of the app's and with a `Dictionary`
- **THEN** both answer as in .NET
