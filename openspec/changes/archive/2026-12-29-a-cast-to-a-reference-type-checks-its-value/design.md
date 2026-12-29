# Design

## Prior art

- **Flutter on the web.** Dart's compiler checks an explicit `as` at every optimization level it has
  (`dart-lang/sdk`, `pkg/compiler/lib/src/options.dart`: `defaultExplicitCastCheckPolicy` is `checked` unless
  `omitAsCasts` is asked for by its own option, while the checks nobody wrote, `omitImplicitChecks`, go at `-O3`). A cast an
  author wrote is a question they asked, so the answer stays.
- **Blazor and .NET MAUI** run .NET, whose cast instruction asks the object's own type.
- **What we do.** The same as Dart for an app's code: a cast C# marks explicit is checked in every build. We differ for the
  code of the framework itself, which Dart checks too, and D3 says why.

## Decisions

### D1. The table of conversions, and not the cast's syntax

`ValueFlow.Apply` is where every conversion the bound tree reports is applied, the implicit ones and the explicit, a
`foreach`'s element and a sequence's. The check is one line there, for a reference conversion that is explicit. Written in the
cast's own strategy, `foreach (Dog dog in animals)` would have gone on handing over a cat.

### D2. What `is` asks, and nothing it refuses

`PatternConverter.TypeTest` answers the test `x is T` writes, or null where nothing the browser holds says. `x is T` over such
a type is a build error, because the app asked a question that has no answer. A cast asked for the value, and most of them are
right: the value passes, as it did.

An object with no class passes too. JSON carries members and no class, so a value a Server Action answers as `object` arrives
as a plain object, and an app that reads it by `((Order)result.Data).Total` works today. A list is no such object.

Rejected: refusing it. The cast would throw over a value that is what the C# says, and the fix the message suggests, another
cast, is not the one that helps.

### D3. The runtime's twins write no check

The library's own C# holds 60 such casts, 56 of them in one function, the element engine's list of each node's children
(`(Pressable)node` under the arm of a switch that already asked the node's kind). A check names the class it asks about, so that function
imports the class of every node there is, and those bring what they are drawn with. Measured on the served set with the rule on for the library: the core, which every page loads,
goes from 194,886 to 236,547 bytes compressed, 41,661 more, with drag and drop, the gesture arena and the focus manager in it. The
twins' casts are held by the suites that run them on both sides and by the fixtures, and an app never writes one. An app's own cast names a class
its page already has.

### D4. The words

`Unable to cast object of type 'System.Decimal' to type 'System.String'.` The target is named by the build, which knows it
whole, its type arguments included. The value is named by what it says of itself, as an unboxing names it: a class of the
app's says its name without its namespace.
