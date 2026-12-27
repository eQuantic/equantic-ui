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
  with EQ2010 where it is written: a call, a method group, a property, an indexer, an event, a deconstruction, and what
  C# calls by no name: the count and the slice of `^` and a range, and an entry of an initializer.
- A type that has a contract of .NET's or of the SDK's only from an interface that stays is refused, once: a plain class or
  a struct where client code names it, a record or a component where it is declared. The browser calls such a contract for
  itself, for a `foreach`, a `using`, an equality, an order and a text, and nothing in the code names the call. No use of it is
  asked, so an array or a list is walked whatever takes the interface.
- A glyph and a resource text of a class that stays are refused where client code names them. A constant is read as its
  value, as before, and so are a parameter's default value and an enum's names and numbers.
- A plain class over a base declared inside a type that stays is refused with EQ2010 where client code names it, and a
  record where it is declared: it crossed with none of its base's members, and said nothing.
- A test walks the table: every way a body reaches a module, against every way a type is kept.

## Impact

- Affected specs: `client-boundary`
- Affected code: `DefaultInterfaceMembers`, `ServerOnlyContracts`, `HostOnlySymbolExtensions`, `TwinBase`,
  `InlinedConstantStrategy`, `Place`, `RangeIndexerStrategy`, `ObjectInitializer`, `ResourceAccessorStrategy`,
  `IterableTwin`
- An app whose client code used such a member stops building, at the line that uses it or that names the type.
