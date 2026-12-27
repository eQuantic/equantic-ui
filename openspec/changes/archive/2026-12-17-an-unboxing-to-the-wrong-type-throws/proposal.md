# Proposal

Closes #2488, a Bug under #2069.

## Why

An explicit unboxing conversion of a value that is not the target type throws `InvalidCastException` in .NET. The twin handed the value on as it was. `(int)o` over a string carried the string into code C# had promised an int, and an argument written after the cast ran before anything threw: `Calls.Pair(b: (int)Steps.Boxed, a: Seq.Int(1))` answered `caught|` in .NET and `caught|1` in the browser, which is how the session proving #2470 found it.

The runtime's `$eq.unbox` asked only a box. A float and an enum member are boxed with their type (#552, #768, #954), so a box of another type was refused, and a value outside a box (an int, a double, a string, a BigInt) passed as it was. An unboxing to a struct of the app's wrote no check at all.

## What Changes

- **A value outside a box is checked against the target, by what it shows.** `$eq.unbox` refuses, with .NET's InvalidCastException:
  - for an `int` and the narrower integers, a value that is not a number with no fraction inside the target's range;
  - for a `long` and a `ulong`, a value that is not a BigInt inside the target's range;
  - for a `double` and a `float`, a value that is not a number;
  - for a `decimal`, a value that is not the runtime's decimal;
  - for a `char`, a value that is not a string of one code unit;
  - for a `bool`, a value that is not a boolean.
- **An enum's unboxing reads the same check over its underlying type**, so a number with a fraction or past that type's range is refused.
- **A struct or a record struct of the app's unboxes through `$eq.unboxTo`**, which takes an instance of its twin's class and refuses anything else, as a type pattern's `instanceof` reads it.
- **`Nullable<T>`** lets null through and checks a value as `T` is checked.
- **What the browser holds alike still passes**, as the wiki states: an int and a double of one value are one number, a char and a string of one character one string, and a float boxed through a type parameter or an interface is the plain number underneath.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `transpiler-expressions`: a new requirement, "An unboxing refuses a value of another type".

## Impact

- **`src/eQuantic.UI.Runtime`:** `utils/unboxing.ts` (new), `utils/box.ts`, `utils/enums.ts`, `eq.ts`.
- **`src/eQuantic.UI.Compiler`:** `Boxing.Unbox` writes `$eq.unboxTo` for a struct of the app's, and `Eq.UnboxTo` is the name it writes. The compiler's surface is a tool's, and it grows by that constant.
- **Tests:** `UnboxingConformanceTests` (Conformance, both sides, typed and untyped), `box.spec.ts` and `enums.spec.ts` (runtime), and the served runtime's budget (Server).
- **Behaviour an app meets:** an unboxing that .NET refuses now throws in the browser too, where it passed a wrong value on.
