## Why

Closes #1946, a sub-issue of #1587.

An app built with `eQuantic.UI.Sdk` gets a `Vectors` class written from every `.svg` under its `Assets` folder, so `new Drawing(Vectors.Mark, 240)` compiles. An app built with `eQuantic.UI.Sdk.Native` got none: its targets never ran eqicon's `vectors` command. A screen written once against `Vectors.<Name>` compiled on the web and failed on Photon, and a Photon app could reach its artwork only by carrying the SVG's text in C# and calling `SvgDocument.Parse` itself, a platform artefact in app code. The desktop sample's desk did exactly that (#1937).

## What Changes

- `eQuantic.UI.Sdk.Native` writes the same `Vectors` catalog from the same `Assets` folder, through the same eqicon command, before the compile. The developer writes nothing: an SVG under `Assets` is a member of `Vectors` on both targets.
- `EQuanticVectorsFile` and `EQuanticVectorsNamespace`, the web SDK's two settings for the catalog, are read by the native SDK too, with the same defaults.
- On Android, an SVG under `Assets` is no longer packed into the package's assets, where nothing read it: the catalog carries the drawing, as the assembly carries the fonts.
- The native SDK's guard for a missing eqicon (EQ4001) names the vector catalog among what needs the tool, and runs before it.
- The desktop sample's desk draws `Vectors.DeskTile` and `Vectors.DeskInk` from two SVGs under its `Assets`, the files the web dashboard draws from.

Parts reached: the native SDK (`Sdk.targets`), a comment of the web SDK's, the desktop sample. The public C# surface does not move. The developer surface gains two lines, the native SDK reading `EQuanticVectorsFile` and `EQuanticVectorsNamespace`, and loses none. Nothing breaks: an app that parsed its SVGs by hand still compiles, and a member it declares named `Vectors` in the app's root namespace would now meet the catalog's, as it would on the web.

An app icon written in C# (`Assets/AppIcon.cs`) is compiled by eqicon on the web with the catalog beside it, so it can draw `Vectors.Launcher`. On Photon it is still compiled without the catalog. Handing it over is #2010, since each platform's icon is drawn at its own moment, the Android one before the compile.

## Principles

- 1, a developer never writes a platform artifact: the SVG under `Assets` is the declaration, and no Photon app parses SVG text again.
- 4, written once, realized per target: a screen that names `Vectors.DeskTile` is the same file on both targets.
- 9, the structural fix and an instrument that fails: each SDK ships its own `Sdk.targets`, so the native SDK carries the web SDK's two targets, and a test compares them element for element and fails on any drift.
