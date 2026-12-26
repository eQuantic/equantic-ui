# Proposal

Closes #3065.

## Why

The served runtime keeps no class's name. Its build asked for every one to be kept (`--keep-names`, #2195), and the embedded bun
does nothing with the flag: of the 580 classes the set exports, 11 hold the name they were written with, and the letter `f` is
the name of four. What still read a name read a letter.

- **A wrong answer.** Of a class that is `IEquatable<decimal>` and `IEquatable<string>`, generic code asks the one its argument's
  type means, and the runtime found it by the name of the argument's class. No value of the served set is called `Decimal`, so
  a decimal its `Equals(decimal)` accepts answered `false`, through `Equals(object)`.
- **Messages nobody can read.** The failure a component's boundary reports, a component that builds itself and a position asked
  for another kind of state named an SDK component by a letter or two.
- **A comparison that held by luck.** A value type of the vocabulary was told by its class's name, and two in two modules can be
  given the same letter. The 106 of today's set have 106 letters, and nothing kept it so.

## What Changes

- eqc writes on a class what tells its types apart: `static $equatableBy`, a test for each type, where the class answers one
  interface for several types. It is the test `x is T` writes.
- A class that answers for its own type and for others is asked the same way. Generic code asked such a class only for its own, so a
  record struct that is `IEquatable<decimal>` too answered a decimal by its members, and a record that is `IEquatable<string>`
  handed another record to `Equals(string)`.
- A value type of the vocabulary is told by its prototype.
- A message names a component by the identity its class carries (`static $typeId`), as C# writes the class's name, and a node by its
  `NodeKind`.
- `--keep-names` goes from the build of the set, with the comments that said what it kept.

A developer writes nothing, and nothing of their code changes.

## Impact

- eqc: `ElementEquality`, `PatternConverter`, the two writers of a class. The runtime: `utils/key-equality.ts`, `utils/hash.ts`,
  `core/component-identity.ts` and the messages that read a name.
- No public API of a contract assembly moves, and no setting.
- `openspec/specs/served-runtime` and `openspec/specs/transpiler-expressions`.
