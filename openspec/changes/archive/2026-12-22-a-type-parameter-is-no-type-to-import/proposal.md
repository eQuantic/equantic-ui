# Proposal

Closes #2661, a Bug under #2498.

## Why

A generic method written in a component crossed wrong in two ways, while the same method in a static class crossed
right:

- **The module imported the type parameter.** `List<T> next = [.. items];` in `Copy<T>` made the component's module
  import `T`, from `@equantic/runtime` where the file is compiled alone and from `./T` in the SDK's own library, whose
  `tsc` refuses it. A parameter that has the name of a type of the app's brought that type's module in.
- **Plain JavaScript kept the type parameters.** `static copy<T>(items)` is a syntax error, so the whole module failed
  to load in the playground and in the design host. Any generic method in a component did it.

Measured on main's compiler at `08c624092`: of 12 generic methods run through a component, none loads in plain
JavaScript. Of the places a component states a type, a local, its type argument, its array, its nullable, its tuple, a
lambda's delegate, a local function's own parameter and a property each imported the parameter.

## What Changes

- **The emitter asks which symbol a name is.** Every name it takes from a declaration for a type to import is asked of
  the model, and a type parameter is none. A file compiled alone answers too, since a type parameter's declaration is in
  the file.
- **A property's type is read as every other declaration's is.** It was read by cutting its text at the first `<`, which
  took a component's own parameter for a type as well.
- **A method's type parameters are written by one rule**, `MethodLowering.TypeParameters`, in TypeScript alone. The
  component's writer and the one of a method with no body each had their own.

Leaving out every name the component declares as a parameter was the other way, and it is wrong in a file compiled
alone: beside `Many<Item>(Item one)`, a method that writes `new Item()` for a type of another file lost its import. In
an app's build the scan of the symbols a component names brings that import in all the same, so only the file compiled
alone shows it.

Nothing an app writes moves, and neither does the contract. `MethodDefinition.TypeParameters`, of the compiler's own
surface, which is never promised, has no reader left and goes.

## Impact

- `src/eQuantic.UI.Compiler/CodeGen`: `TypeScriptEmitter`, `MethodLowering`; `Models/ComponentDefinition`, `Parser/ComponentParser`.
- `tests/eQuantic.UI.Conformance.Tests/GenericMethodOfAComponentConformanceTests`,
  `tests/eQuantic.UI.Compiler.Tests/ReferencedProjects/ATypeParameterIsNoTypeToImportTests`.
- `openspec/specs/transpiler-names` and `openspec/specs/transpiler-classes`: one requirement each.
