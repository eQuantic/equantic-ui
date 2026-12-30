# Design

The family's design is `icon-buttons-selection-chips-and-progress-take-their-look-from-the-theme` (D7 to D10 are this
slice's), and the bar's sizes are #3057's design (`a-selection-control-and-progress-take-a-size`, D1 to D3, D7's last
row, D8's bar and D9). This file states what this slice builds and where it differs from the two.

## Prior art

**Flutter** keeps one `ProgressIndicatorThemeData` of nullable members: `trackGap`, `stopIndicatorColor`,
`stopIndicatorRadius`, `linearMinHeight`, `borderRadius`, and `year2023`, which picks the old anatomy. The indeterminate
motion is private constants, and there is no size. **Compose** splits it between token files (colours, thicknesses, the
stop's 4, the gap of 4) and `ProgressIndicator.kt` (the stop's inset, `LinearAnimationDuration = 1750`, the easing of
each line's head and tail), with `gapSize` and `drawStopIndicator` as parameters of the composable. **.NET MAUI** states
one colour. **Blazor** (Fluent UI) states a thickness enum and a stylesheet. The family design's "Prior art" has each
read in full; #3057's has the sizes.

## Decisions

### D1. The bar is three parts, and a size lays over them

`ProgressTheme.Track`, `.Indicator` and `.Stop` are the look of every size. `ProgressTheme.BarSizes`, a
`ProgressSizes`, states each size's `ProgressParts` (the same three) and the `DefaultSize`. `ProgressBar` takes
`SizeVariant? size = null` last; with none stated it is the instance style's `BarSizes.DefaultSize`, then the theme
slot's, then `IAppTheme.Controls.DefaultSize`, then `Medium`. `Prominent` goes (#3057, D9).

### D2. A nearer layer beats a farther layer's size, and the merge holds it

The layers are the SDK's `ProgressTheme.Default`, the theme's slot and the instance's `style`, each laying its parts and
then its cell of the size. A theme built with `With` carries the SDK's values in one record, so `ProgressTheme.Merge`
folds what the nearer record states for every size into each size the farther one states, as `SizeStyles.Merge` folds
its `All`. So `PhotonTheme.With(progress: new() { Track = new() { Height = 6 } })` draws 6 at every size, and nothing is
read as unsaid for being equal to what is beneath, which is what a record with its ladder in another slot needs (#815)
and this one does not.

### D3. Whole or what remains, and the stop

`ProgressTrack.Whole` is today's tree: one row that carries the track's look, with the indicator and the counterweight as
flex weights. `ProgressTrack.Remaining` puts the track's look on the counterweight, `TrackGap` from the indicator. A
track look that states more than a row draws (a border, padding, a shadow) is a box around the row.

The stop is drawn where a layer states it, on a determinate bar, at the end of the whole bar, so it stays when what
remains of the track is shorter than it. The track's padding is what the track holds its content in: it insets the stop,
and under `Whole` the indicator too. An indeterminate bar draws its track whole under both anatomies and no stop: the
segment moves by a transform, and a track cut around it would need a second motion.

The indicator takes the track's height where it states none, so a theme that says one height gets one bar.

### D4. The sweep and the shimmer are motions

`ProgressTheme.Sweep` and `.Shimmer` are `MotionSpec`s, handed to the `LoopMotion` the two already build. The straight
curve, which the vocabulary now names (`Curve.Linear`, beside the three it had), is handed on as a loop with no curve,
which is the markup Photon's theme has today. Reduce Motion stays the
realizers' rule: the bar's segment stands still and the skeleton's glint is not drawn, whatever the theme states. A slot
holds a motion for the first time: `ThemeBridge` writes it as it writes a motion role, and the twin reads it.

### D5. The refresh and the skeleton

`RefreshThreshold` is the room the pulled content makes, the most it is pulled and what a release must pass;
`PullToRefresh.Threshold`, a constant a theme could not move, goes. `RefreshSpinner` states the spinner's size
(`IconSize`) and ink (`Foreground`), and anything else it states is a box around it; `RefreshSurface` is a box the
spinner stands in the middle of. `Skeleton`, `SkeletonLine` and `SkeletonCircle` are the three shapes' looks, each whole
and laid over the component's own box, so a size a part states wins over the one the component writes, as for every
part. `SkeletonGlint` is the band's colour.

### D6. Photon's theme and Material's

`ProgressTheme.Default` states what the three drew, plus the bar's XSmall (2), Small (3), Large (8) and XLarge (12);
`PhotonTheme` answers it. `MaterialTheme` states the linear indicator: 4 high and 8 at `Large`, the track
`SecondaryContainer` over what remains, 4 from an indicator in the variant's colour, a stop of 4 inset by half of what the
track is higher than it, and a sweep of 1750 ms on the emphasized accelerate curve, the last two from
`ProgressIndicator.kt` since no token file states them.

## Where this differs from the two designs

| The design says | This builds | Why |
|---|---|---|
| `ProgressTheme.Prominent`, a set | `BarSizes` and `size` | #3057 removes `Prominent`; building it would be work to delete |
| Material's indeterminate as the source draws it | one segment on the sweep, the track whole | the SDK's sweep is one segment; two lines on keyframes need what `LoopMotion` does not say |
| (nothing) | the gap is taken from the bar's length before the weights | Compose measures the indicator over the whole width; the row's gap shortens it by at most the gap |
| (nothing) | Material states no pull to refresh | the family design and task 5.3 name the linear indicator alone, and Material's indicator comes down over the content, an anatomy the component does not have |

## Each target, and what holds it

| | The web | Photon | The guard |
|---|---|---|---|
| What a control says | role, name, value, no live region | the same | `ProgressFamilySemanticsTests`, in both suites, written before the first edit |
| Photon's own | the markup it lowered to | the same commands | the variant matrix, the parity fixture, the transpiled pins |
| Material's bar | its boxes | the same | goldens at 0, 40 and 100 percent with the gap and the stop asserted |
| A motion | the loop's duration and curve | the same value at a time | a theme that states another, read from the lowered node and the display list |
| Reduce Motion | the generated rule on `.eq-loop` | the loop at rest | a test per target |

No realizer changes.

## Sources, each read on 2026-12-30

- <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/LinearProgressIndicatorTokens.kt>,
  version 41.1.19: `TrackThickness` 4, `ActiveThickness` 4, `Height` 4, `StopSize` 4, `StopTrailingSpace` 0,
  `TrackActiveSpace` 4, and `LargeHeight` 10, which this change does not take (see below).
- `tokens/ProgressIndicatorTokens.kt` beside it: indicator and stop `Primary`, track `SecondaryContainer`, every shape
  full.
- `ProgressIndicator.kt`, one folder up: the track from `progress + min(progress, gap)`, the stop a circle of
  `min(4, height)` inset by `min((height - stop) / 2, 6)`, drawn on a determinate bar alone;
  `LinearAnimationDuration = 1750`, `LinearIndeterminateProgressEasing = EasingEmphasizedAccelerate`, which
  `tokens/MotionTokens.kt` states as `0.3, 0, 0.8, 0.15`.
- `pulltorefresh/PullToRefresh.kt`: threshold 80, a container of 40 in `SurfaceContainerHigh` at elevation level 2, a
  spinner of 16 with a stroke of 2.5 in `OnSurfaceVariant`. Read, not stated (see the table above).
- Material Components for Android,
  <https://raw.githubusercontent.com/material-components/material-components-android/master/docs/components/ProgressIndicator.md>:
  "Track height: Thick (8dp)", a corner of 4 with it, `trackStopIndicatorSize` 4, `indicatorTrackGapSize` 4.

The guide's thick bar is 8 and the token file's `LargeHeight` is 10. The design (#3057, D8) states 8, the guide's, and
this change keeps it.
