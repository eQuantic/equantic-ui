# A type parameter's zero is its argument's

## Why

C# decides `default(T)` by the type argument, and JavaScript erases type arguments. Every zero of a type parameter was null in
the browser: `Make<int>(3)` answered three holes, an `out T` set to `default` handed back a struct that was not there and the
caller threw, `new Slot<int>().Held` was null where .NET holds 0, and `EqualityComparer<T>.Default.Equals(value, default)`
was false over 0 (#2961). Nothing in the build said so. Two requirements wrote the limit down, for an argument a generic body
leaves out and for the elements `Array.Resize` adds.

## What Changes

- A generic function whose body asks for the zero of a type parameter, itself or through a function it calls, takes it from
  its caller, in front of its parameters, as a function that makes one. One that asks for none takes nothing.
- An instance of a generic type whose code asks for its own parameter's zero is made of its closed type's class, which answers
  it. The class is the twin with the zeros on its prototype, made once for each closed type.
- The statics of a static generic class, which are already one set for each closed type, hold their closed type's zeros.
- What the server sends of a closed type says the zeros too, so a value rebuilt from the wire answers them.
- EQ2024 refuses what nothing can tell, at the line and only over a value: a static of a generic type that is not static, a
  method that answers for one a referenced assembly declares, and a method of another assembly that implements an interface's.

## Impact

- Affected specs: `transpiler-expressions`, `transpiler-classes`, `transpiler-bcl`.
- Affected code: `TypeParameterZeros` (new, the owner), `DefaultValue`, `BoundArguments`, the strategies that write a call, a
  method group, `new` and a deconstruction, `RecordTypeEmitter`, `TypeScriptEmitter`, `HydrationSpec`, and the runtime's
  `closures.ts` and `hydrate.ts`.
- **BREAKING** for an app that reads a static of a generic class, which is not static, through a value's closed type: it read
  null in the browser and the build now refuses it with EQ2024.
- The served runtime grows by 264 bytes gzipped.
- No twin of the SDK's own takes a zero: an app calls them through the SDK's assemblies, which say nothing of it.
- Not covered: `new T()` stays EQ2003, and a test against a type parameter EQ2016.
