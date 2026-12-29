# Proposal

Closes #3050, a Bug under #2901.

## Why

A cast to a reference type checked nothing in the browser. Where the value is not of the type, .NET throws an
`InvalidCastException` at the cast, and the twin handed the value on: `(string)o` over a decimal was the decimal, and
`(Dog)animal` over a cat went on as a cat C# had promised was a dog, until a member it has not was read, or for good. A
`catch (InvalidCastException)` an app wrote for it never ran. #2488 closed the same gap for an unboxing (`(int)o`, `(Point)o`)
and left a reference type out.

## What Changes

- **An explicit conversion to a reference type is checked where C# runs it**, with .NET's exception. A null
  passes. It is one rule, in the one table of conversions, so it holds wherever C# makes that conversion: the cast an app
  writes, a `foreach` that names the type of its items, and `Cast<T>()`.
- **It asks what `x is T` asks**, and lets through what the browser cannot tell, where `x is T` says no.
- **The refusal's words name both types**, the held one by its JavaScript class where it is an app's: a twin says no .NET
  name of its own yet (#2985).
- **What the browser cannot tell apart passes, as it did**: an interface of .NET's or one with type arguments, a class of
  .NET's the runtime has nothing of, a type parameter, the elements of a list and of an array. So does an object with no class
  of its own, which is what a value the server wrote as `object` arrives as.
- **A cast the compiler proves writes nothing**, as before: an upcast, and a cast to the type the value already has.
- **The runtime's own twins write no check** (design, D3).

An app changes nothing. One that relied on a wrong cast going through meets the exception .NET throws on its server.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `transpiler-expressions`: a new requirement, "A cast to a reference type refuses a value of another one".

## Impact

- **`src/eQuantic.UI.Compiler`:** `Strategies/ReferenceCast.cs` (new), which `ValueFlow.Apply` asks for a downcast, and
  `CastStrategy`, which hands the elements' downcast to the same table. `Eq.CastTo` names the helper: a tool's surface.
- **`src/eQuantic.UI.Runtime`:** `utils/reference-cast.ts` (new), and a string among the types `$eq.unbox` knows.
- **Neither the contract's public surface nor the developer surface moves.** Photon is untouched: there C# runs as it is.
- **Follows** `docs/PRINCIPLES.md`'s rule that a construct answers in the browser what it answers in .NET, or is refused.
