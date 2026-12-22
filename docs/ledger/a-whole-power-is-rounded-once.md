- **2026-12-22 · A whole power and a scale by a power of two are rounded once**: two Bugs under #2498
  ([#2671](https://github.com/eQuantic/equantic-ui/issues/2671), found by the spreadsheet's formulas, and
  [#2712](https://github.com/eQuantic/equantic-ui/issues/2712), found beside it). `Math.Pow` crossed as the engine's own, and
  JavaScriptCore multiplies a whole power out and rounds at every step: 447 of the 2,301 powers of 2 to 40 by 2 to 60 ended
  in another digit in Safari than on the server. The runtime multiplies it itself, keeps beside each product what rounding
  lost, and rounds once; a power by a fraction or a negative number stays the engine's, which asks a library there. A base of
  1 answers 1 under `NaN`, as in .NET. `Math.ScaleB` wrote `x * 2^n`, and 2^n alone leaves what a double holds where the
  answer may not, so `ScaleB(5E-324, 1074)` was `Infinity`; it goes by steps now. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
