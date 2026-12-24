# A static is one, whichever class names it

## Why

C# finds a base class's static through a derived one's name: `Kid.Shared` is `Bag.Shared`, and there is one. The browser
wrote the name the C# used. Classes extend each other there, so a read through `Kid` found the base's until the first
write, and that write made a property of its own on `Kid`: from there on the two answered apart, and the build said
nothing (#2885).

## What Changes

- A static read, written, called or subscribed to through a derived class's name is named by the class that declares it,
  as a static of a base interface already was (#2655). The same place decides both.
- One that a derived class declares again with `new` stays its own.
- A static generic class's closed types are not part of this, and a base that is a generic class that is not static keeps
  one set for all its closed types (#2813).

## Impact

- Affected specs: `transpiler-classes`.
- Affected code: `TypeReceiver`, `IdentifierStrategy`, `MemberAccessStrategy`.
- The module of a page that names a static through a derived class imports the base's module, and the derived one's only
  where something else of it is used.
