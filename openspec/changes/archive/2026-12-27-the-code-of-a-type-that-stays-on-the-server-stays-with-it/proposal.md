## Why

A type the build keeps on the server has no module, and the documentation says its code stays there. The build
held that for the type itself and not for what other types take of it. An interface declared inside a
`[ServerOnly]` class stays on the server, and the body of its default method was still written into the twin of
every type that crosses and takes the default (#3190). No diagnostic said so. The same question had two more
answers in the tree: a glyph of such a class was written into the module that names it, and a class over a base
declared inside such a type was built over an import nothing wrote.

## What Changes

- A default an interface declares inside a type that stays on the server is in no twin, whichever type takes it:
  a class, a record, a struct, a component or a nested type, through an interface that crosses or not. The helpers
  it calls stay with it.
- The type that takes it crosses without the member. Client code that uses the member, through any type, is refused
  with EQ2010 where it is written: a call, a method group, a property, an indexer, an event, a deconstruction, a
  `using`, a `foreach`, and a text .NET asks `IFormattable` for.
- The same refusal reaches a `ToString` of `IFormattable` that is marked `[ServerOnly]`, which an interpolation or
  `string.Format` calls by no name.
- A glyph of a class that stays is refused where client code names it. A constant is read as its value, as before.
- A plain class over a base declared inside a type that stays is refused with EQ2010 where client code names it.
- A test walks the table: every way a body reaches a module, against every way a type is kept.

## Impact

- Affected specs: `client-boundary`
- Affected code: `DefaultInterfaceMembers`, `ServerOnlyContracts`, `HostOnlySymbolExtensions`, `TwinBase`,
  `InlinedConstantStrategy`, `Place`, `StringConversion`
- An app whose client code used such a member stops building, at the line that uses it.
