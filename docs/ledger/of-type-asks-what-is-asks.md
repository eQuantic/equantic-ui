- **2026-12-22 · `OfType<T>()` keeps what `is T` accepts, and `Cast<T>()` reads an element as a cast does**: a Bug
  under #2498 ([#2626](https://github.com/eQuantic/equantic-ui/issues/2626)). `OfType` had a type test of its own, by
  the type's spelling: `OfType<long>()` kept the ints and left the longs, a decimal was any number, and an exception, a
  `char`, a list or an interface was a name no module declares, which threw when the query was walked. It goes through
  the test every type pattern goes through now, handed the type the source holds its elements as, and a member or a
  float leaves its box. `Cast` handed its source back, so `Enum.GetValues<Tone>().Cast<int>()` answered the keys: it
  converts what .NET's walk converts. `o is int?`, `o as Tone?` and `o is List<int>` were true for any value that is not
  null and are tested. Both strategies write the IR. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-sequences`, `openspec/specs/transpiler-expressions`).
