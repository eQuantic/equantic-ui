# Design

## Prior art

Flutter has no equivalent: Dart evaluates arguments in the order they are written, named ones included, and
a program gives no way to ask about the moment a class's statics are initialized, since Dart initializes a
static field lazily at its first read. There is no transpiler between the two orders there to keep. Blazor
and .NET MAUI run the C# on the .NET runtime, where the rule this change reproduces is the runtime's own.

The prior art is C#'s and the runtime's rules for when a static field is initialized:

- **C# spec, evaluation order.** The arguments of a call are evaluated in the order they are written, a named
  one included (the spec's "Argument lists"). A read of a field is an argument like any other, so its place
  is observable only where reading it runs code.
- **C# spec and ECMA-335, `beforefieldinit`.** A type with no static constructor of its own has its static
  field initializers run "at or before the first access of any static field" (ECMA-335, II.10.5.3.2): the
  runtime may run them at any time up to that access, and never after it. A type with a static constructor
  runs it exactly at the first access, so the read is the moment something runs. The C# compiler marks the
  first kind `beforefieldinit`.
- **Roslyn.** `IFieldSymbol.IsStatic`, `IsReadOnly` and `IsConst`, and the type's `StaticConstructors`, are what
  the semantic model answers for source. For a type read from an image it answers none, and the type
  definition's `beforefieldinit` flag and its IL are what say.

What this costs the people who use the SDK: nothing, and what it saves is a temporary in the twin of every
out-of-order named call that passes such a field. What it does differently: eqc has to write the order out in
JavaScript, which has no named arguments, so it asks the question the runtime's rule answers.

## Context

`BoundArguments.PassedAsWritten` (`Fixed`) is where a call read from its syntax decides which arguments run
nothing. It excused a compile-time constant, read from the C#, and a lambda. A `static readonly` field is
read once from the first access on and never again assigned, so it joins them when reading it runs nothing.

## Decisions

1. **The twin runs a static initializer lazily, at the first read, when the type's statics are not plain
   fields.** `TypeInitializer.Orders` says so for a type with a static constructor or an initializer that is not
   a constant, and the twin then reads `static get small() { return Lazy.$init().small; }`. .NET finishes the
   initializer at or before the first access, so what it does can never land after an argument written after the
   read: `Pair(b: Lazy.Small, a: Log(1))` with `Small = Log(4)` logs `41` in .NET, and passed as written the twin
   logged `14`. A read of such a type keeps its place. An initializer that throws goes the same way.
2. **The rule for source is the emitter's own predicate.** The type's one declaration is in a tree the compilation
   has a model for, and `TypeInitializer.Orders` is false for it: its statics are plain fields, set when the
   module loads, and a read runs nothing. The rule asks the function the emitter asks, never a second copy of it.
   A type of several declarations, or one with no model, keeps the temporary. The same predicate answers the read
   inside the type's own initializers, which can see a write that follows it
   (`static readonly string Label = Pair(b: Small, a: Small = 7)` reads `7,4` in .NET): such a type orders its
   statics.
3. **A type read from an assembly is exempt when it is `beforefieldinit` and its static constructor only builds
   values.** Roslyn's `StaticConstructors` lists none for a type read from an image, with a declared constructor or
   without one (measured), so it cannot say; the flag of the type definition does. Whether the twin of such a type
   is lazy is not known from the C# (the vocabulary's are hand-written modules with plain fields, the component
   library's are transpiled and lazy), so the exemption holds only where WHEN the initializer runs shows nowhere:
   `ConstructionsOnly` reads the IL of the static constructor and of every constructor it calls, and accepts
   literals, reads and writes of the type's own statics, stores into the object being built, and calls of
   constructors of the assembly or of `System.Object`'s. A call to any other method, a read or write of another
   type's field or of another object's, a branch, an exception region, an array or a division answers no, and so
   does the construction of a type that declares a static constructor, which the first construction runs. An image
   with no file to read answers no, and so does a reference assembly, which says it is one with
   `ReferenceAssemblyAttribute`: it is what a build hands eqc for a project it references, and it leaves the static
   constructor out, so its types read as ones that initialize nothing (measured on a library written both ways).
   No is always safe: it keeps the temporary. The vocabulary's statics an app passes
   (`SizeValue.Fill`, `EdgeInsets.Zero`, `Color.Black`, and the spacing steps of #2448) are held by a test that
   fails when one of them stops being built from values, naming it.
4. **The argument is the one the bound tree passes.** The operation asked is the `IArgumentOperation`'s value,
   where the conversion C# inserts at the parameter shows (`Pay(b: Steps.Small)` passes `Money.fromInt(...)`, a call
   that runs when the argument is passed), for a constant as for a field. The walk goes through the implicit
   identity, numeric, reference, boxing and nullable conversions: a user-defined conversion is a call, a tuple
   conversion runs the conversions of its elements, and an explicit one can throw where it stands (a checked
   narrowing, an unboxing, a downcast), so each keeps the argument in its place.
5. **The requirement says which calls.** The exemption is `PassedAsWritten`'s, the path of a call read from its
   syntax: a method, and a vocabulary type's constructor read that way. A constructor call read from the bound tree
   (`BoundArguments.Pass`, a `: base(...)` or `: this(...)` clause) holds every argument that does something, as it
   did, and takes no exemption.

## Risks / Trade-offs

- A static constructor a base type declares is not the field's type's: a derived type's initializers do not
  run it, so it is not asked.
- A type of the vocabulary whose initializer is not built from values (a call, a constructor that logs) keeps the
  temporary where the exemption would shrink a pin: the cost is a temporary, never a wrong order.
- A generic type's static field is one per construction; the rule reads the type's declaration, which is
  the same for every one.

## Open Questions

None.
