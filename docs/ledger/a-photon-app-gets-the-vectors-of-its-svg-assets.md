- **2026-11-29 · A Photon app gets the `Vectors` catalog of its SVG assets**: only `eQuantic.UI.Sdk` ran eqicon's
  `vectors` command, so a screen that named `Vectors.DeskTile` compiled on the web and failed on Photon, and the
  desktop sample's desk carried its two SVGs as text in C# and parsed them itself. `eQuantic.UI.Sdk.Native` now
  carries the web SDK's two targets and their two properties, writes the same catalog from the same `Assets` folder
  before the compile, and leaves the SVGs out of an Android package's assets, where nothing read them. eqicon
  removes the catalog an earlier build wrote once no drawing is left, which on Photon, with no prune of stale
  generated files, kept `Vectors.Mark` compiling after its file was gone. Each SDK ships
  its own `Sdk.targets`, so a test compares the two definitions element for element. Without the change the desk
  does not compile (`CS0103` on `Vectors`), and a consumer of the native SDK gets no catalog
  ([#1946](https://github.com/eQuantic/equantic-ui/issues/1946)). Proposed and archived through OpenSpec
  (`openspec/specs/vector-catalog`).
