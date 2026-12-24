# A component's initializers read its parameters

## Why

`private string _name = person.Name;` in a component with a primary constructor started without `person` in the browser
([#2772](https://github.com/eQuantic/equantic-ui/issues/2772)). The server drew the page right, and the browser then
replaced it with an error, or with `undefined` where the field read the parameter itself. A component's twin wrote each
field's initializer on the class, which JavaScript runs as soon as `super()` returns, and stored the parameters after.

Two more answers were wrong for the same reason. A property's initializer ran after every field's, whatever order they
are written in, and a component's own base ran its constructor before the derived type's initializers. #571 had put a
plain class's in C#'s order.

## What Changes

- A component's constructor starts its members itself, in the order C# starts them, wherever the order can be told: an
  initializer reads a parameter, two kinds of member run code, or the component derives from one of its own.
  Everywhere else the class starts them, as it did, so most components are written as they were.
- A parameter is held on the instance only where a member reads it, as a plain class's is. EQ1007 no longer refuses a
  component's parameter that only an initializer reads beside a member of its name: `long Count = count` and
  `PolicyHref = policyHref?.Trim()` answer as .NET does, where the constructor had written the parameter over them.
- A component's property that a derived type can override keeps its value in a store under accessors, as a class's
  does (#591, #615), and every type of a chain has a store of its own, a class's and a record's too. On one slot, what
  a base's constructor wrote to the property and what the base started its own as could not be told apart, so
  `new Untitled("Ana").Title` answered `Untitled`.
- A base's constructor that reaches a member a derived type supplies reads that type's first value. The derived
  constructor evaluates its values where C# does and hands over a function that writes them, and the topmost constructor
  that can reach one takes it before its body runs. JavaScript gives a derived constructor no `this` until `super()`
  returns, and #571 had left the difference standing for classes, where `Slug = Title.ToLowerInvariant()` threw. eqc
  reads the constructors' bodies to tell which chains need it, so the others are written as they were.
- A parameter a type's members read, beside a member it inherits of the same name, is held in a slot named after the
  type, in the twin and in the document: `Title` of the base and `title` of the page are two values.
- A component's constructor that chains with `: this(…)` runs the one it reaches, as C# does: its arguments, the
  members' initializers, the base's constructor and that one's body, then its own. The twin has the widest constructor
  alone, and it guessed what the other did, a store for each parameter of a property's name.
- A record that overrides a property its base keeps a value of is rebuilt from the wire through its constructor, so the
  base's value is there and it equals the one built in the browser.
- A read and write of a property with no setter (`W++` in a constructor) reads the getter and writes the store.
- **BREAKING** for eqc's own surface, which is a tool's: `WithConstructorParametersInScope` and
  `ConstructorParametersInScope` go. A flag could not say which of the two places an initializer reads.

## Prior art

- **Flutter.** Dart runs a class's field initializers and its constructor's initializer list before the superclass's
  constructor. A field's initializer reads no parameter of an ordinary constructor: a widget passes it through
  `this.name` or the initializer list. The order is the language's, on every target.
- **Blazor.** The C# runs as C#: a component's initializers are .NET's. A parameter arrives as a property, set after the
  constructor.
- **.NET MAUI.** The same: a control is a C# object.

Neither has a second language to keep the order in. Ours has, and the order is C#'s, since the page runs the same C#
on the server.

## Impact

`eQuantic.UI.Compiler`: `ComponentInitializers`, `ConstructorPhase`, `TwinConstructor`, `TypeScriptEmitter`,
`IdentifierStrategy`, `MemberAccessStrategy`, `InvocationStrategy`, `PropertyStore`, `HydrationManifest`,
`MembersOnOneName`, `OverloadedMethods`, `ShadowedRuntimeMembers`, `HandedStarts`, `HeldParameterExtensions`. `eQuantic.UI.Server` names an override's store in
the document (`HydrationContract`), and the runtime reads it back (`twin-json.ts`) and adopts a value through an
accessor of the instance's own (`adopt-member.ts`). `handed-starts.ts` holds what a constructor handed over until its
base takes it, 0.3 KB of the served runtime.

An `HtmlElement` subclass keeps the order it had: that half is
[#1541](https://github.com/eQuantic/equantic-ui/issues/1541), and is not taken here.
