- **2026-12-14 · The runtime's twins' maps are a build output, no longer committed**: a Bug under #2069
  ([#2164](https://github.com/eQuantic/equantic-ui/issues/2164)). The 508 maps committed beside the twins held their
  mappings on one line each, so any two pull requests that moved a line of the same C# conflicted on its map: four of
  the five pull requests that went DIRTY on 2026-12-09 conflicted on `UI.ts.map` alone, and since the factories were
  split one per module (#2242), two pull requests touching `UI.cs` conflicted across about a hundred `UI$*.ts.map`. The runtime's project now
  writes them into its `obj` with `eqc twin-maps`, through `RuntimeTwins`, the one place the twins' sources and
  compiler settings live, which the twins' test goes through too, and the Server builds the runtime's set with
  them there. Measured: the 508 maps the build writes are main's committed ones byte for byte, and the Server built
  from main and from the change serves the same set, every file and map. `NoSourceMapIsCommitted` fails
  when a source map is committed again. Proposed and archived through OpenSpec, with no requirement of the product
  moving.
