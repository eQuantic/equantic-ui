- **2026-12-26 · A plain text needs no formatter**: the second slice of #2339
  ([#3045](https://github.com/eQuantic/equantic-ui/issues/3045)). `$"{count}"` compiled to a call of .NET's formatter saying
  there is no format, so a page that writes a count was served the number pictures, the currencies and the exact digits of a
  double. eqc writes `$eq.text.plain(count, 'int32')` now, and an alignment as `$eq.text.aligned`, and the formatter is called by
  a format string alone. A value's own text is a module that reaches none of it, a float's and a double's shortest digits
  included, and `Math.Round` left the rest of the mathematics, which the core brought to round a colour. A test on the set's
  metafile names the way back to the formatter if one appears. The core frees next to nothing while `$eq` still holds every
  helper; the next slices are what free it (`openspec/specs/served-runtime`, `openspec/specs/transpiler-expressions`).
