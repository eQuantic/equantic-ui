# Proposal

Closes #3365, a Bug.

## Why

Generic code that writes a value of its type parameter as text writes what JavaScript holds. `Show(Tone.Cold)` over
`string Show<T>(T value) => $"<{value}>"` is `<cold>` in the browser and `<Cold>` in .NET, `Show(0.1f)` is `<0.10000000149011612>`, and a
record closed over an enum, `new Boxed<Tone>(Tone.Cold)`, prints `Boxed { Value = cold }`. A list, a color or a tuple of floats that a
`Func<T>` answers, that a sequence holds or that is lent by `ref` prints as JavaScript prints it. A `dynamic` that holds an enum's member or a
float does the same. The build says nothing.

A value handed to a `T` is told its text there where it has somewhere to keep it, which is what #2883 did. An enum's member and a float are a
JavaScript text and a number, which have none, and what a function answers reaches the body through no place that could tell it.

## What Changes

- **A record closed over such a type is written by the type the code names**: `new Boxed<Tone>(Tone.Cold)` prints `Boxed { Value = Cold }`, in a
  text, by `ToString()`, inside another record and held as an `object`.
- **BREAKING**: generic code that writes a value of its type parameter as text, closed over a type whose text nothing tells there, fails the
  build with EQ2004 where it is closed. It wrote another text than .NET, in silence. The message says to hand the text, or to take a
  `Func<T, string>` beside the value.
- **BREAKING**: a local `dynamic` that is given an enum's member or a float and is written as text fails the build where it is written.
- **BREAKING**: a record closed over such a type, held as a base record that says nothing of the type, fails the build where its text is written.

Generic code that hands such a value on, compares it, counts it or keeps it builds as it did.

## Prior art

- **Flutter**: Dart carries the type arguments at run time, and every value, an enum's member among them, answers its own `toString()`, so a
  generic body writes what the value says.
- **Blazor and .NET MAUI**: .NET's own runtime. A `T` is the type it was closed over, and `value.ToString()` is that type's.

The browser carries no type argument, and a generic body that knew its own at run time is the decision #755 leaves open. Until then the
text is written where the type is known, and refused where it is not, at the line that names the type, which is the one the app can change.

## Impact

- Affected specs: `transpiler-bcl`.
- Affected code: the walk over generic code leaves `ComparedParameters` for `GenericCode`, which asks of each code what it does with the
  values of its type parameters. `ComparedParameters` says which types it may compare, `WrittenParameters` which it may write,
  `ToldValues` which values were told their text, `HandedByGenericCode` what generic code hands an object to keep, and `ClosedRecords` writes a
  record by the type it was closed over.
