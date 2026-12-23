# Proposal

Closes #2671 and #2712, two Bugs under #2498, and #2822, one under #2736.

## Why

`Math.Pow` crossed as the engine's own `Math.pow`. JavaScriptCore, the engine of Safari and of every browser on iOS,
multiplies a whole power up to the thousandth out and rounds at every step, so `Math.Pow(Math.PI, 12)` is
`924269.1815233739` on the page where the server that rendered it first answered `924269.1815233737`. Of the 2,301 powers of
2 to 40 by 2 to 60, 447 ended in another digit, and of 3,000 rates compounded over the months of a loan, 2,966 did. A page
that compares such a value, or prints it with all its digits, differs from .NET on an iPhone alone.

`Math.ScaleB` crossed as `x * Math.pow(2, n)`, and the power alone leaves what a double holds past 1023 or below -1074,
where the answer may not: `Math.ScaleB(5E-324, 1074)` is 1 in .NET and was `Infinity`, and `Math.ScaleB(0, 2000)` is 0 and
was `NaN`.

`Math.FusedMultiplyAdd` multiplied its operands out by the same split, which overflows past 1.3E300, and added its two
error terms, rounding them, before the sum: `Math.FusedMultiplyAdd(1E301, 1, 0)` was `NaN`, and a sum on a middle but for
its last digits went to the wrong side.

## Prior art

- **Flutter.** `dart:math`'s `pow` compiles to JavaScript's `Math.pow` (`js_runtime/lib/math_patch.dart`), so a Flutter web
  app has Safari's digits. Dart's `pow` promises no last digit.
- **Blazor.** .NET runs in WebAssembly over its own C library, musl, whose `pow` is within 0.54 of a last digit whatever the
  browser is.
- **.NET MAUI.** It runs .NET itself, over the platform's C library.
- **JavaScriptCore.** `operationMathPow` multiplies a whole exponent up to `maxExponentForIntegerMathPow` out for speed, and
  asks the C library for every other one. V8 asks its own library for all of them.

What this does differently: the page keeps the engine's `Math.pow` where the engine asks a library, and multiplies a whole
power itself with what each product lost kept beside it, so the answer is rounded once. A C library's `pow` in the runtime
would have brought its tables with it, to right the same digits.

## What Changes

- `Math.Pow`, `double.Pow`, `MathF.Pow`, `float.Pow`, and the `Exp10` and `Exp10M1` of both types, answer the double nearest
  a whole power from the third to the thousandth. A base of 1 under `NaN`, and of -1 under an infinite exponent, answers 1,
  as .NET does, where JavaScript answers `NaN`.
- `Math.FusedMultiplyAdd` and `double.Lerp` are worked out over operands between 1 and 2, and rounded once.
- `Math.ScaleB` and its `double`, `float` and `MathF` spellings scale by steps that a double holds, and round once.

What it does not change: a power by a fraction or by a negative number is the engine's. .NET asks the platform's C library
and promises no last digit, so for a few powers in a thousand the server itself answers the double next to the nearest one.

## Impact

- `src/eQuantic.UI.Runtime/src/utils/dotnet-math.ts`: `pow` and `scaleB`, reached as `$eq.math`.
- `src/eQuantic.UI.Compiler/CodeGen/Strategies/Primitives/PrimitiveStaticStrategy.cs`: the templates that name them.
- Two twins of the shared library call the first, the table's scroll and the sheet's reader of values.
- `openspec/specs/transpiler-bcl`: one requirement.
