- **2026-12-22 · A whole power, a scale by a power of two and a multiply-add are rounded once**: two Bugs under #2498
  ([#2671](https://github.com/eQuantic/equantic-ui/issues/2671), found by the spreadsheet's formulas, and
  [#2712](https://github.com/eQuantic/equantic-ui/issues/2712), found beside it). `Math.Pow` crossed as the engine's own, and
  JavaScriptCore multiplies a whole power out and rounds at every step: 447 of the 2,301 powers of 2 to 40 by 2 to 60 ended
  in another digit in Safari than on the server. The runtime multiplies it itself, keeps beside each product what rounding
  lost, and rounds once; a power by a fraction or a negative number stays the engine's, which asks a library there, but the
  one by -0.5, which Safari and Firefox answer as one over the root, a digit off for a third of what it is asked
  ([#2826](https://github.com/eQuantic/equantic-ui/issues/2826), under #2736). A base of
  1 answers 1 under `NaN`, as in .NET. `Math.ScaleB` wrote `x * 2^n`, and 2^n alone leaves what a double holds where the
  answer may not, so `ScaleB(5E-324, 1074)` was `Infinity`; it goes by steps now. `Math.FusedMultiplyAdd`, over the same
  split of a product, was `NaN` past an operand of 1.3E300 and a digit off on a middle
  ([#2822](https://github.com/eQuantic/equantic-ui/issues/2822), under #2736). Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
