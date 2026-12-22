## 1. The catalog on Photon

- [x] 1.1 `eQuantic.UI.Sdk.Native`'s `Sdk.targets` declares `EQuanticVectorsFile`, `EQuanticVectorsNamespace`, `_EQuanticVectorInputs` and `EQuanticVectors` as the web SDK does, the catalog written before the compile, and leaves `Assets/**/*.svg` out of the Android assets
- [x] 1.2 The native guard EQ4001 runs before `EQuanticVectors`, and an `Assets` folder is among what asks for the tool
- [x] 1.3 Check: `VectorCatalogSdkTests` builds a consumer of each SDK with an SVG under `Assets` against this build's eqicon and reads the catalog it compiles, and fails for the native SDK without 1.1

## 2. One definition

- [x] 2.1 `VectorCatalogOnBothSdksTests` compares the two SDKs' targets and properties, comments and the moment aside
- [x] 2.2 `EveryProgramTheSdksStartTests` names the program the native SDK starts for the catalog and the arguments it hands it, under a folder whose name holds what a shell reads
- [x] 2.3 The developer surface's baseline records the native SDK reading the two properties

## 3. The desk

- [x] 3.1 The desktop sample's desk draws `Vectors.DeskTile` and `Vectors.DeskInk` from two SVGs under its `Assets`, and `DeskTiles` keeps only the image tiles
- [x] 3.2 Check: `StudioDeskTests` reads the catalog's drawings back against the SVGs and renders the desk through `PhotonHost`, whose frame tiles the catalog's drawing at its aspect

## 4. Documentation

- [x] 4.1 The wiki's Assets page, in every language it is written in, says the device SDK writes the catalog too
- [x] 4.2 A ledger entry under `docs/ledger/`, citing #1946
