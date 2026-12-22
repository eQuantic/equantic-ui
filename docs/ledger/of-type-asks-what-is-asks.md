- **2026-12-22 · `OfType<T>()` keeps what `is T` accepts, and `Cast<T>()` reads an element as a cast does**: a Bug
  under #2498 ([#2626](https://github.com/eQuantic/equantic-ui/issues/2626)). `OfType` had a type test of its own, by
  the type's spelling: `OfType<long>()` kept the ints and left the longs, a decimal was any number, and an exception, a
  `char`, a list or an interface was a name no module declares, which threw when the query was walked. It goes through
  the test every type pattern goes through now, handed the type the source holds its elements as, and a member or a
  float leaves its box. `Cast` handed its source back, so `Enum.GetValues<Tone>().Cast<int>()` answered the keys: it
  converts what .NET's walk converts. `o is int?`, `o as Tone?` and `o is List<int>` were true for any value that is not
  null and are tested. `xs is int[]`, refused everywhere as a package's type, is tested where the type of `xs` says what it
  holds, and stays refused over an `object`, since no array in the browser says it. A type the browser has no test for, a
  `Guid` or a delegate, is refused over elements that may be anything, where the shared test would have kept them all. An
  array of an integer is read as one of its other sign and of every enum over either, as the CLR reads it, a list of such
  arrays asked for as arrays of the other is a build error, and a type C# converts to the one asked for in no way holds
  none. A source that is a sequence of two types says neither of them: a match's groups are one of groups and of pairs of
  a name and a group, and a reference assembly names the pairs first. A value tuple held as `object` is an array in the browser, so it passes for a list, as a list of any type does.
  Both strategies write the IR. Proposed and archived through OpenSpec (`openspec/specs/transpiler-sequences`,
  `openspec/specs/transpiler-expressions`).
