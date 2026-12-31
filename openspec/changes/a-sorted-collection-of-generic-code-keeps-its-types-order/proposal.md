# Proposal

Closes #3314, a Bug.

## Why

A `SortedSet<T>`, a `SortedDictionary<T, …>` or a `SortedList<T, …>` made inside generic code, where `T` is the code's own type
parameter, is built with no order in the browser: nothing there says what `T` is, so it compares by `<`. `Set(new[] { "b", "B", "a" })`
enumerates `B,a,b` where .NET enumerates `a,b,B`, two decimals compare as objects, and an enum's members as the texts they cross as.

## What Changes

- **The collection orders its values by what each shows it is**: a number, a text in the culture, a date, a tuple by its items, an object
  by its own `CompareTo`, a null first, and two of a type that does not compare throw, as .NET's default comparer does. It is the
  comparer an item of a tuple already goes through (#3290).
- **BREAKING**: generic code that makes one, closed over a type whose value does not say its order in the browser, a `char`, a `Guid`, an
  enum or a tuple that holds one, fails the build with EQ2004 where it is closed. It kept them in the wrong order.

## Prior art

- **Flutter**: `SplayTreeSet<E>` with no comparer calls `Comparable.compare` on the values, which each value answers at run time.
- **Blazor and .NET MAUI**: .NET's own runtime, where `Comparer<T>.Default` is chosen by the type argument.

The browser carries no type argument, so the value is asked, as Dart asks it. What a value can't answer is refused where the type is
written, which is where the app can change it.

## Impact

- Affected specs: `transpiler-bcl`.
- Affected code: `ValueOrdering`, `ComparedParameters` and the runtime's `ordering`.
