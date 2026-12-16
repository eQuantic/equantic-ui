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
  runtime may run them at any time before that. A type with a static constructor runs it exactly at the first
  access, so the read is the moment something runs. The C# compiler marks the first kind `beforefieldinit`.
- **Roslyn.** `IFieldSymbol.IsStatic`, `IsReadOnly` and `IsConst`, and the type's `StaticConstructors`, are what
  the semantic model answers.

What this costs the people who use the SDK: nothing, and what it saves is a temporary in the twin of every
out-of-order named call that passes such a field. What it does differently: eqc has to write the order out in
JavaScript, which has no named arguments, so it asks the question the runtime's rule answers.

## Context

`BoundArguments.PassedAsWritten` (`Fixed`) is where a call read from its syntax decides which arguments run
nothing. It excused a compile-time constant, read from the C#, and a lambda. A `static readonly` field is
read once from the first access on and never again assigned, so it joins them when reading it runs nothing.

## Decisions

1. **The rule is the bound tree's.** The argument's operation, through conversions that run no code (a
   user-defined conversion is a method call, so it stops the walk), is an `IFieldReferenceOperation` whose
   field `IsStatic`, `IsReadOnly` and not `IsConst`, and whose containing type has no static constructor.
2. **A static constructor is any, not an implicit one.** Roslyn lists a type's explicit static constructors
   in `StaticConstructors` (a source type's synthesized one for its field initializers is not among them,
   which is what `beforefieldinit` means). A type from metadata that has one is read as having one: the
   answer is to keep the temporary.
3. **The initializers' own effects are not this rule's.** A `beforefieldinit` type whose field initializer
   does something observable runs it at an unspecified time in .NET, so no program can depend on its place
   among the arguments; eqc's twin runs a static initializer when the module loads.
## Risks / Trade-offs

- A static constructor a base type declares is not the field's type's: a derived type's initializers do not
  run it, so it is not asked.
- A generic type's static field is one per construction; the rule reads the type's declaration, which is
  the same for every one.

## Open Questions

None.
