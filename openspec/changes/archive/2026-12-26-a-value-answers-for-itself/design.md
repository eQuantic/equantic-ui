# Design

## Prior art

- **Flutter** gives a type the text of itself as a method (`toString`, `compareTo`, `hashCode`), called through the value, so a
  generic caller names no type and the compiler drops the types an app never builds. `intl` formats a date through a class the
  app imports, never through one function that takes anything.
- **Blazor** and **.NET MAUI** ship .NET, where the same question has the same answer: `string.Format` asks the argument for
  `IFormattable`, `ICollection<T>.Add` is a virtual call, `Convert.ToInt32(object)` asks for `IConvertible`. The formatter knows
  no type of the caller's. The trimmer keeps what those interfaces reach.

What we take is .NET's own shape, which is also what C# means at each of these sites. What differs is the granularity: there is no
trimmer over the runtime's set, so what a helper names, every page that calls it downloads. An interface asked through the value
is what leaves a type out.

## Decisions

### 1. The answers live on the class, under symbols

A symbol property on the prototype is invisible to JSON, `Object.keys`, a spread and the reconciler's walk of a component's
members, and cannot meet a member an app's own twin declares, as a name such as `toText` could. The symbols are in a leaf module that
imports only types, held by the test that reads the metafile.

*Rejected: a registry (`registerFormatter(Decimal, …)`) each type's module fills when it loads.* It needs a walk of the prototype
chain per value or a map keyed by constructor, and a side effect of loading a module, which a bundler may drop. *Rejected: `value.format(…)`,
a plain member.* A twin of an app's record with a `Format` method of its own would be asked for its text through it.

### 2. A value hands over what it is, and its text is written beside the type

A `Decimal` gives its mantissa and scale to `decimalText`, and a date its clock in ticks, its kind and its offset to `dateText`.
Neither module names a class, so the test on the graph covers them, and only a page with a date brings `date-text.ts`. A moment
is ticks alone: the formatter rebuilt one from the date's year, month, day, hour, minute, second and millisecond, and asked for
the fraction of a second apart.

### 3. A wrapped number says its number

What goes into `string.Format` boxed (`FormatNumber`) and a boxed `float` are numbers of a type to the formatter, not values with
a text of their own, so a format reaches them as it reaches an `int`. They answer `NUMBER`, asked before `TEXT`. A boxed enum
member answers `TEXT`, which writes its name or the format an enum takes.

### 4. The formatter reads no native `Date`

No C# produces one: `DateTime` has had a twin since #606. The branch that read one asked the browser's zone, and the specs that used
it now format the twin, against the same fixture written from .NET.

### 5. What stays a test of the class

`HashSet` in `ICollection<T>.Add` and `Dictionary` in `Remove` are asked by class still: the core builds both (the reconciler's
dictionary, the element engine's sets), so naming them brings nothing.

## The order of the answers

Behaviour is the order of the tests, so a conformance suite pins it on both sides before the move: a value of every kind held as
an `object`, with no format, with one it takes and with one it does not, aligned, in three cultures and in the invariant one inside a
page of another; every collection behind `ICollection<T>`; the sign of every number a guard reads; `Convert` and an unboxing of
every type.
