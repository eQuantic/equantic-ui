# A class reads a kept-out class's constant

## Why

Two places where a class's module said other than what C# says.

- **A constant of a class kept on the server** (#3026). C# writes a constant as its value, and so does the build, so a
  page may read `Vault.Most` of a `[ServerOnly]` class. A class, a record or a static class of the same app could not: the
  module held the value and named no `Vault`, and the build refused it with EQ2010. The net under the fences reads every
  name the class's syntax holds, and asked of each whether it stays on the server before asking whether the module
  names it. A component's net asks that first.
- **The store of a property that answers for a null field** (#3028). C# infers that the field of
  `get => field ?? ""` may be null, and takes a null into it with no warning. The twin declared the store with the
  property's type, so the runtime's `tsc` refused the write, and `SheetValue` had to write `null!` where C# asks for
  nothing.

## Prior art

- **Flutter**: a `const` of Dart is its value in every library that reads it, and no import of the class outlives the
  compile. A private field behind a getter states its own nullability (`String? _text`), beside the getter's `String`.
- **Blazor and MAUI** compile C# alone, so both answers are C#'s own: the constant folds, and the compiler infers the
  field's nullability from the getter. We read that answer from the same compiler, in place of asking the developer for
  an annotation.

## What changes

- The import net of a class's module and of a static class's functions refuses only a name the module holds.
- The store of a property is declared with a null where C# gives its field one, for an instance and for a static.
- `SheetValue.Text` loses its `null!`.

## Impact

- Capabilities: `client-boundary` (one requirement completed), `transpiler-classes` (one added).
- Code: `TypeScriptEmitter`, `RecordTypeEmitter`, `TypeInitializer`, `PropertyStore`.
- An app that met EQ2010 for a constant builds. Nothing that built changes what it does: a store's annotation is erased.
