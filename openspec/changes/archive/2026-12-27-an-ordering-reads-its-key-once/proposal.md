# Proposal

Closes #2767, #2991 and #3283, sub-issues of #2901 and #3142 (known defects before 1.0).

## Why

An ordering read the key of both sides at every comparison, and compared the two with `<`.

- A key that draws was another at each comparison, so `items.OrderBy(_ => Random.Shared.Next())`, the usual shuffle, gave some orders near
  twice as often as others. The build refused the draw where it could see one, and a `Guid.NewGuid()` or a method that draws went through.
- A `string` ordered by code unit, a `decimal` by its text, an enum by its member's name and a tuple by the text of its array, where `Max`,
  `List<T>.Sort` and the sorted collections already asked the one table that says how a type orders. A list the server drew by price came
  back in another order.
- A comparer handed to the call was dropped, and a `ThenBy` of an ordering held in a local sorted it again by its own key alone.

## Prior art

- .NET: `EnumerableSorter` computes every key of a level before it sorts, and sorts a map of places with the place as the last tiebreak.
  `First` and `Last` of an ordering are one walk that keeps the best element's keys (`CachingComparer`). Both are what the runtime does now.
- Flutter: `List.sort` takes a comparison, and `sortedBy` of `package:collection` reads each key once and sorts the pairs.
- Blazor runs .NET's own LINQ, in WebAssembly or on the server. .NET MAUI does too.

## What Changes

- The runtime has the orderings (`OrderedQuery` in `query.ts`), and `minBy` and `maxBy` (`linq.ts`). eqc writes a call of each with the
  order of its key, by `ValueOrdering`, the table `Max` and the sorted collections read, or the comparer the call is handed (`SortOrders`).
- That table orders a tuple by its items in turn, a `Guid` by its text, whose digits stand in the order .NET compares its fields, and the key
  of an ordering held as `object` or as an interface by the type each value shows it has, a tuple's items included. An argument guard and
  `Guid.CompareTo(Guid)` read it too.
- An ordering is a value that holds its keys, so `ThenBy` refines one held anywhere.
- `Count()` of a query counts what it hands over, and an ordering's reads no key, nor does one of what `Skip` and `Take` leave of it, whose
  `First` and `Last` are one walk as .NET's `SkipTakeOrderedIterator` makes them.
- The table takes a `CompareTo` written as an explicit member of `IComparable<T>` or `IComparable`, or given by an interface of the app's:
  the twin has held it under the interface's name since #3097. It was left out, so every ordering over it was refused, and a `SortedSet`
  or a `SortedDictionary` found its values equal and kept one. A sorted collection of a type that is not comparable, or is
  `IComparable<T>` of another type alone, throws as .NET's does, and one held as an interface orders by what each value is.
- A collection expression adds each element to its `SortedSet` in turn, as C# writes it, so of two equal ones the first stays.
- A draw inside a key builds.
- An ordering over a type with no faithful order in the browser, a type parameter the first of them, is refused with EQ1004, where it was
  ordered by `<`. The message says to take a `Comparison<T>` beside the key and hand the comparer it makes. So is a `MinBy` or a `MaxBy`
  over a type parameter with neither `class` nor `struct`, whose answer for no element nothing in the browser says.

## Impact

- eqc: `OrderByStrategy` (which takes `Order`, `OrderDescending`, `MinBy` and `MaxBy` from the table of templates), `SortOrders`,
  `ValueOrdering`, `CountStrategy`. The runtime: `query.ts`, `linq.ts`, `ordering.ts`.
- `openspec/specs/transpiler-sequences` and `transpiler-bcl`.
- **BREAKING** for an app that ordered by a key typed as a type parameter: it hands a comparer. And for one that takes the `MinBy` of a type
  parameter: it constrains it. A `char` held as an `object` orders as a text, in the culture, where it ordered by its code: #3169 orders it
  as a char.
- Principles: a page draws in the browser what the server drew. One concept is written once.
