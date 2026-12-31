## MODIFIED Requirements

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
