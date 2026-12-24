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
- The module evaluates the derived class's module first, with an import that names nothing (`import "./Circle";`). A base whose
  own module reaches the derived class, `static Shape Default => new Circle(4)`, cannot be entered by the base: `class Circle
  extends Shape` would run before there is a `Shape`, and the page would not load.
- A base that is a generic class is left to the derived class's name. It has one twin for all its closed types (#2813), whose
  statics .NET keeps apart, and `Users : Store<Users>` and `Orders : Store<Orders>` would count together.
- So is a base whose name a local, a parameter or a loop's variable has where the static is named.

## Impact

- Affected specs: `transpiler-classes`.
- Affected code: `TypeReceiver`, `IdentifierStrategy`, `MemberAccessStrategy`, and the writers of a module's imports
  (`TypeScriptEmitter`, `RecordTypeEmitter`, `JsModuleWriter`).
- The module of a page that names a static through a derived class imports the base's module, and evaluates the derived
  one's before it, as it did when it named the derived one.
