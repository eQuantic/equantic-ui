# Tasks

`design.md` names each decision. No realizer changes.

## 1. Before the first edit

- [ ] 1.1 What each of the three says, on both targets and under both shipped themes, pinned
      (`ProgressFamilySemanticsTests` in the web and the engine suites).
- [ ] 1.2 Compose's linear indicator and pull to refresh, and the Android library's guide, read and written under
      `design.md`'s Sources.

## 2. The vocabulary, C# and its twin

- [ ] 2.1 `ProgressTheme`: the parts, `ProgressParts`, `ProgressSizes`, `BarSizes`, `TrackExtent` (`ProgressTrack`,
      appended to `EnumValueAbiTests`' baseline), `TrackGap`, `Sweep`, `Shimmer`, the refresh's and the skeleton's
      parts, `Default` and `Merge`; its nine members go.
- [ ] 2.2 A `MotionSpec` as a slot's leaf: `ThemeBridge`, the twin's reader, the census's second value.
- [ ] 2.3 `PublicAPI.Unshipped.<branch>.txt` through `./scripts/public-api.sh update`; read the diff.

## 3. The components

- [ ] 3.1 `ProgressBar`: the size, the parts, the track whole or remaining, the stop, the sweep; `Prominent` goes.
- [ ] 3.2 `PullToRefresh`: the threshold and the two parts.
- [ ] 3.3 `Skeleton`: the three shapes' parts, the glint and the shimmer.

## 4. The two themes

- [ ] 4.1 `PhotonTheme` answers the default; `MaterialTheme` states the linear indicator.
- [ ] 4.2 The pins: under `PhotonTheme` nothing that existed moves; goldens of Material's bar at 0, 40 and 100 percent.
- [ ] 4.3 A browser spec under `tests/e2e`: the sweep and the shimmer under a theme, and under Reduce Motion.

## 5. Documentation and the census

- [ ] 5.1 `CatalogLookTests`: the family's baseline holds `kept:` lines alone for the three.
- [ ] 5.2 The slot plan and `docs/design/tokens.json`, a ledger entry, the served runtime's delta.
- [ ] 5.3 The wiki in its five languages, `Upgrading`'s entry, and what `equantic-web` says of it.
- [ ] 5.4 `./scripts/check-openspec.sh`; archive the change before the merge.
