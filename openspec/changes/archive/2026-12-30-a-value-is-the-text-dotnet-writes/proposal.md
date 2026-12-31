# A value is the text .NET writes

Closes #2883, #2987, #2992 and #3176, bugs under #3142 and its earlier parts.

## Why

What a value writes depends on its type, and the browser holds several types as one JavaScript value. Where the static type still says
what the value is, eqc writes the text from it. Where C# stops saying it, the browser wrote its own:

- `object o = (1, "b"); o + "a"` wrote `1,ba`, and an `object` that holds a list wrote its items (#2883).
- `record Named(IReadOnlyList<int> Items)` printed `Items = 1`, where .NET names the list's type (#2987).
- `object held = Color.White` wrote `[object Object]` (#2992).
- A `ToString` that answers null and a `dynamic` that holds none wrote the word `null` (#2883).
- A record that keeps a key out of its text by declaring `PrintMembers`, which is how C# does it, printed the key (#3176).

## What Changes

- A value handed to an `object`, a `dynamic`, an interface, or a parameter, a field or a property of a `T`, carries the text .NET writes
  for it: a tuple, a pair and an anonymous object their members, each as its own type writes it, a collection and a delegate the name of
  their type, and a color, a curve and a frame's tick their record's text.
- A collection held as an interface (`IReadOnlyList<int> xs`) never writes its items. A member of a record, a tuple, a pair or an
  anonymous object writes the name of the type it holds, as .NET does, and anywhere else its text is `System.Collections.IEnumerable`, the same on every page.
- A null adds nothing to a text where C#'s types say one may arrive. A `string` declared to hold a text and given none is #2894's.
- A record's text is written through the `PrintMembers` it declares, and so is the text of a record derived from it.
  `base.PrintMembers(builder)` is called as C# calls it, over a base that declares none too.
- An `object` added to a `dynamic` fails the build with EQ1004. .NET binds it when it runs, and only a string there makes a sum.
- A `[ServerOnly]` `PrintMembers` fails the build with EQ2010 where it is declared, as a `[ServerOnly]` `ToString` does.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-bcl`: the text of a value held as something that does not say its type.
- `transpiler-exceptions`: a null that is thrown with a `!`.
- `transpiler-expressions`: a null as a text, and an `object` added to a `dynamic`.
- `transpiler-records`: a record's own `PrintMembers`.
- `transpiler-vocabulary-values`: the text of a value held as data, held as an `object`.
- `client-boundary`: a `PrintMembers` kept on the server.

## Impact

eqc and the runtime's text writer. An app writes nothing new. A page that wrote a collection of a record's shows its type's name where it
showed the items, which is what the server already rendered for it. The served runtime grows by the text a value carries, and its
delta says by how much.
