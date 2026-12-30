# A progress bar, a pull to refresh and a skeleton take their track, their stop and their motion from the theme

Closes #2999, the third of the three slices of #2572 (slice 6 of
`docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), a sub-issue of feature #2452 of epic
#1035. The whole family's design is `icon-buttons-selection-chips-and-progress-take-their-look-from-the-theme`; this
change delivers its task group 5 and takes over its requirements. It also delivers the progress bar's part of #3057 (a
size for the selection controls and the progress bar), since that design removes `Prominent`, which this slice would
otherwise have built as a set of parts for the next one to delete.

## Why

`ProgressBar`, `PullToRefresh` and `Skeleton` read nine slot members, each a number or a colour, and write the rest
themselves: the sweep's and the shimmer's durations, the pull's threshold, the spinner's colour, the skeleton's shapes.
No theme can draw Material 3's linear indicator (the track only past the indicator, a gap, a stop at the end), state how
fast an indeterminate bar sweeps, or give a bar a third thickness.

## What Changes

- `ProgressTheme` states each part as a `PartStyle` (the bar's `Track`, `Indicator` and `Stop`; the refresh's surface
  and spinner; the skeleton's block, line and circle), the glint as a `ThemeColor`, the sweep and the shimmer as
  `MotionSpec`s, the anatomy as a `ProgressTrack` with its `TrackGap`, and the pull's threshold.
  `ProgressTheme.Default` states what the three drew, in roles, and `PhotonTheme` answers it.
- The nine members of the old slot go.
- A progress bar takes a `size`, and `ProgressTheme.BarSizes` states each size's parts. `ProgressBar.Prominent` and
  `prominent:` go: a thicker bar is a larger one.
- `MaterialTheme` states the linear indicator from Compose's token files.

## For an app

`ProgressBar(value, prominent: true)` becomes `ProgressBar(value, size: SizeVariant.Large)`, and a theme or a `style:`
that states the slot writes parts: `new ProgressTheme { Track = new() { Height = 6 } }` where it wrote
`new ProgressTheme { BarHeight = 6 }`. Under `PhotonTheme` nothing is drawn differently. Under `MaterialTheme` a
determinate bar draws Material's gap and stop.

## Prior art

**Flutter.** `ProgressIndicatorThemeData` states `linearTrackColor`, `linearMinHeight`, `borderRadius`, `trackGap`,
`stopIndicatorColor` and `stopIndicatorRadius`, and a flag, `year2023`, chooses between the two anatomies. It has no
size, no motion (the indeterminate curves and the 1800 ms of its controller are private to `progress_indicator.dart`)
and no theme for a skeleton, which Flutter does not ship. **Jetpack Compose** states the indicator in token files and
takes the gap, the stop and the durations as parameters and constants of `ProgressIndicator.kt`; its pull to refresh
reads `PullToRefreshDefaults`. **.NET MAUI** has `ProgressBar.ProgressColor` and the platform's drawing. **Blazor**
(Fluent UI) states a `ProgressThickness` of two values and leaves the look to the web component's stylesheet.

What we do better: one shape for each part (a `PartStyle`), the anatomy a value named for what it does instead of a
year, the motion a theme's to state and crossing to the browser, five sizes by one name, and Reduce Motion honoured by
the realizers whatever the theme states.

## Capabilities

### Modified Capabilities

- `theme-slots`: the progress slot's parts, sizes, anatomy, motions, default, and Material's linear indicator.
- `catalog-look`: the three write no look.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `ProgressTheme` rewritten; `ProgressParts`, `ProgressSizes`,
  `ProgressTrack` arrive; `PhotonTheme`.
- **Components**: `ProgressBar`, `PullToRefresh`, `Skeleton`; `PullToRefresh.Threshold` goes.
- **Material**: the slot.
- **Realizers**: no change; `ThemeBridge` writes a `MotionSpec`. **Runtime**: the twins in `shared/theme-slots.ts`,
  the generated design system, the transpiled components.
- **Public surface**: `eQuantic.UI.Primitives` and `eQuantic.UI.Components`. **Developer surface outside C#**: does not
  move.

## Principles

It follows 4 (written once, realized per target), 5 (the vocabulary speaks no target's language), 6 (Flutter first),
13 (in preview, break and leave nothing behind) and 15 (composed from the base and customized all the way) of
`docs/PRINCIPLES.md`; it bends none.
