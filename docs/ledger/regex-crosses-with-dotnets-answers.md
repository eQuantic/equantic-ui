- **2026-12-16 · Regex crosses with .NET's answers**: `System.Text.RegularExpressions` did not cross. The build refused
  most of it, four members passed it and failed in the browser, and the static `IsMatch` read its pattern as
  JavaScript reads one, although over 30 measured cases no setting of either engine agrees with the other. The runtime
  now reads a pattern with .NET's grammar, its errors .NET's at .NET's offsets, and writes a `RegExp` the browser runs
  as .NET would: the classes as code-unit sets written whole, Unicode as .NET's, the case folded as the culture folds
  it (measured equal over the BMP in the invariant culture, en-US and tr-TR), the anchors over the line feed alone, and
  the groups numbered as .NET numbers them. What the browser cannot match as .NET does is refused when the pattern is
  built, never matched differently. eqc maps `Regex`, `Match`, `Group` and their collections to the twin, which is an
  entry of the runtime's set of its own (`standalone-modules.ts`): about 10 KB gzip that only a page using a regex
  downloads, and a guard fails when the core reaches it. A seeded comparison of thousands of patterns over texts that
  tell the engines apart found where .NET's own two engines disagree, and the twin gives the documented answer there,
  and one of malformed patterns found that `[\w-.]` was refused and that .NET, reading a pattern twice, reports another
  error than the first one a reader meets. Neither held an atomic group in a lookbehind, which matched nothing: a
  run that puts every construct inside every other found it
  ([#1131](https://github.com/eQuantic/equantic-ui/issues/1131)). Proposed and archived through OpenSpec
  (`openspec/specs/runtime-regex`).
