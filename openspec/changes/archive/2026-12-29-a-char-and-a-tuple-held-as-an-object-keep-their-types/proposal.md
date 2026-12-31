# Proposal

Closes #3169, a sub-issue of #3142 (known defects before 1.0).

## Why

C# boxes a value that goes into an `object`, an interface or `ValueType`, and the box says what type it is. In the browser an enum's member
and a float went into a box (#552, #2499) and a char did not: it is a string of one character there, so `(object)'a'` equalled `"a"`, was a
`string` to a type test, and ordered as a text, `a,b,B` where .NET orders `B,a,b` by code. Inside a tuple nothing was boxed at all, so
`(object)(1, Tone.Warm)` ordered by the name of the member, and `o is (int, char)` was true for any value.

## Prior art

- Flutter: Dart has no char, and every value carries its type at run time, so `Object o = tone` answers `is Tone`; a record carries the
  types of its fields and is compared by them. Compiled to JavaScript, an int and a double of one value are one number, which Dart documents
  as a difference of that target.
- Blazor: .NET itself runs in the browser, so a box is a box.
- .NET MAUI: the same, in process.

Here the page is JavaScript with no .NET under it, so what the type is has to be kept where JavaScript loses it, and nowhere else: a box for
the values a JavaScript value does not tell apart.

## What Changes

- A char held as an `object`, an interface or `ValueType` keeps its type, as an enum's member and a float do: it equals, hashes, orders,
  converts and unboxes as .NET's.
- A tuple and a pair boxed into one box the items that need it, so each answers by its type in `Equals`, a set, a dictionary, `Distinct` and
  an order.
- A type test, a pattern, `as`, `OfType` and a cast of a tuple or a pair over a value held so ask how many items it has and what each is.
- A char boxed only to be written, in an interpolation, a `string.Format` or a `string.Concat`, is written as it is, with no box.
- A cast to `string` of a value held as an `object` or an interface asks whether it is a text, and throws .NET's InvalidCastException for one that is
  not. It asked nothing, so a char's box would have gone on where a text was promised.
- What knows no type of a box takes the value out of it: a cast to a type parameter, a typed `Equals` of the app's called through its
  interface, an element of an `IEnumerable` in a loop or a `Cast` that names its type, and a script of the page's handed an analytics event.
- What C# boxes with no conversion written there is boxed: the left of a `??`, each element of a sequence held as an `IEnumerable`, an
  `IList` or an `Array`, in a loop, a `Cast` or a spread, and what an implementation of an interface's member hands on as an `object`.

## Impact

- eqc: `Boxing`, `ValueFlow`, `PatternConverter`, `CompareToStrategy`, `ConvertStrategy`, `OfTypeStrategy`, `CastStrategy`, `LinqSource`,
  `ArrayStaticStrategy`, `ForEachStatementStrategy`, `CollectionExpressionStrategy`, `NullCoalescingStrategy`, `MemberAccessStrategy`, `Place`,
  `StructuralEqualsStrategy`, `PrimitiveEqualsStrategy`, `ConsoleStrategy`, `ElementEquality` and `ExplicitImplementations`.
- The runtime: `box.ts`, `marks.ts`, `tuples.ts`, `list-of-any.ts`, `unboxing.ts`, `ordering.ts`, `key-equality.ts`, `linq.ts`, `number-convert.ts`
  and `analytics.ts`.
- No public surface moves. Code that leaned on a boxed char being a text answers otherwise, as .NET does: `Convert.ToInt32((object)'7')` is 55
  and was 7. Upgrading says so.
- What a server sends inside an `object` member arrives with no type, as before (#3165): a char sent so is a text of one character, which a
  cast to `char` takes, and which `o is char` and `o.Equals('a')` no longer do.
- What stays as it is: a value boxed in generic code, whose type parameter is no type in the browser (#755), so `(T)o` with a `T` that is
  `object` gives a value with none; a value held as `dynamic`, which goes into an `object` with none either; an `object` that reaches a `dynamic` through a type alone, a method's parameter behind a delegate or an interface and a `List<object>` read as a `List<dynamic>`, which keeps its box there; a bare member of an anonymous object; `(int, char?)` and `(int, char)`, which no value tells apart;
  `(object)(1, (object)'x') is (int, char)`, true since the item's own box answers;
  and `OfType<char>()` over a sequence that says nothing of its elements, which the build refuses as before.
- Principles: a page answers in the browser what .NET answers.
