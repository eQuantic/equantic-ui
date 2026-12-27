- **2026-12-26 · `Distinct` and the `By` operators are held over records of doubles, decimals and records**: since
  #925 they find an element or a key as the type's default comparer does, and no case ran them over a record of a
  `double?`, whose null, NaN and two infinities the old JSON key took for one and .NET keeps as four, a record of
  `1.0m` and `1.00m`, a record of records or a tuple of records. Four cases execute them on both sides, and all four
  fail over the old lowering ([#3054](https://github.com/eQuantic/equantic-ui/issues/3054)).
