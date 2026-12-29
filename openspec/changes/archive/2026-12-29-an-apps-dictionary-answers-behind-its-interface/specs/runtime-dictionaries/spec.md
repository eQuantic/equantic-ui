## ADDED Requirements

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
