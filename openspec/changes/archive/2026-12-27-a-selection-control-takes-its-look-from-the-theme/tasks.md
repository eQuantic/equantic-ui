# Tasks

## 1. Measure what the design rests on

- [x] 1.1 What a control says (role, name, value, state), on the web and in Photon's semantics, pinned before any
      edit; the variant matrix, the transpiled pins, `ThemeBridgeTests` and the census as cut.
- [x] 1.2 A state layer and layout, on the web and on Photon.
- [x] 1.3 A box inside a `Draggable`, while it is dragged, on both targets.
- [x] 1.4 `Slider.kt`, `Switch.kt`, `Checkbox.kt`, `RadioButton.kt` and their token files, read whole.
- [x] 1.5 The theme's JSON in bytes under `PhotonTheme` and `MaterialTheme`, before any edit.

## 2. The vocabulary, C# and its twin in the same commits

- [x] 2.1 `CheckboxParts`, `CheckboxTheme`, `RadioParts`, `RadioTheme`, `SwitchParts`, `SwitchTheme`, `SliderTheme`
      with their `Merge`; `SelectionControlsTheme` with the four and its `Default`; its 22 members and `DensityPair`
      go. Their twins and the bridge's pin, read line by line.
- [x] 2.2 An empty `PartDiff` crosses as an empty object and is read back as one.
- [x] 2.3 `PublicAPI.Unshipped.<branch>.txt`; read the diff.

## 3. The four controls

- [x] 3.1 The one order a control lays its sets in, written once.
- [x] 3.2 `Checkbox.Build` and `RadioGroup.Build`: the parts from the sets; the state layer where one is stated, no
      node added where none is; the label a part.
- [x] 3.3 `Switch.Build`: the handle by its centre, its travel the track's width less its height; the state layer
      about the handle.
- [x] 3.4 `Slider.Build`: its five parts, `HandleGap`, the group's disabled opacity from `Container.Disabled`, then
      the theme.
- [x] 3.5 `PhotonTheme` answers the default; `MaterialTheme` states the four from the token files.
- [x] 3.6 Proof: the matrix's four files byte for byte; the switch's handle on both targets under `MaterialTheme`
      (16, 24, 28, 28 about one centre per side); a checked box in error filled with the error role; 1.2's test on the
      real controls; goldens on both targets with an assertion beside each; a browser test hovering a Material
      checkbox; what a control says unchanged.

## 4. The census and the documents

- [x] 4.1 `CatalogLookTests`: the family's lines for the four regenerated and each remaining one given its `kept:`
      reason; a source test per component.
- [x] 4.2 The ledger entry under `docs/ledger/`, citing #2998.
- [x] 4.3 `./scripts/check-openspec.sh`.
- [x] 4.4 A switch's handle and an avatar's presence dot stay on their control in a column that stretches it (#3103):
      seen failing in a browser (168 and 188 pixels away) and on Photon, then held on both.
