## ADDED Requirements

### Requirement: A progress bar's track is whole or what remains, and may end in a stop

`ProgressTheme.TrackExtent` SHALL be a `ProgressTrack`: `Whole`, the indicator drawn over the whole track, or
`Remaining`, the track drawn only past a determinate bar's indicator, `TrackGap` from it. A `Stop` part SHALL be drawn
at the end of a determinate bar where a layer states its look, inset by the track's padding, and nowhere else. A bar's
`Track` and `Indicator` SHALL be drawn with every member their looks state, the indicator as high as the track where it
states no height.

#### Scenario: Material's bar at 40 percent

- **WHEN** a progress bar of 0.4 is drawn under `MaterialTheme`
- **THEN** its indicator and the rest of its track are two bars 4 apart, and a dot of 4 stands at the track's end

#### Scenario: Both ends of Material's bar

- **WHEN** a progress bar of 0 and one of 1 are drawn under `MaterialTheme`
- **THEN** the first is a whole track with its stop, and the second the indicator alone with no gap

#### Scenario: Photon's bar

- **WHEN** a bar is drawn under `PhotonTheme`
- **THEN** the indicator lies over one whole track, with no stop, byte for byte as before

### Requirement: A progress bar takes a size

`ProgressBar` SHALL take `SizeVariant? size`, and `ProgressTheme.BarSizes` SHALL state each size's `Track`, `Indicator`
and `Stop` and the size a bar takes when none is stated, which is otherwise the theme's `Controls.DefaultSize` and then
`Medium`. Each layer (the SDK's default, the theme's slot, the instance's style) SHALL lay its parts and then its size's,
so that what a nearer layer states for every size beats what a farther one states for one. `ProgressBar.Prominent` SHALL
NOT exist: a thicker bar is a larger one.

#### Scenario: The five sizes of Photon's bar

- **WHEN** a bar is drawn at each of the five sizes under `PhotonTheme`
- **THEN** it is 2, 3, 4, 8 and 12 high, and the medium and the large are what the thin and the prominent bar drew

#### Scenario: A theme that states one height

- **WHEN** a theme is `PhotonTheme` with a progress slot laid over it that states a track of 6
- **THEN** a bar of every size is 6 high

#### Scenario: Material's thick bar

- **WHEN** a large bar is drawn under `MaterialTheme`, and a small one
- **THEN** the large one is 8 high and the small one 4

### Requirement: A slot states a motion

A slot MAY hold a `MotionSpec`. `ProgressTheme.Sweep` SHALL state how long an indeterminate bar's sweep takes and on
which curve, and `ProgressTheme.Shimmer` a skeleton's glint, each crossing to the browser as every slot member does.
Where the person asked for less motion, the bar's segment SHALL stand still and the skeleton SHALL be drawn whole with no
glint, whatever the theme states.

#### Scenario: A slower sweep

- **WHEN** a theme states `Progress = new ProgressTheme { Sweep = new MotionSpec(2000, Curve.Standard) }`
- **THEN** an indeterminate bar's loop lasts 2000 ms on the web and on Photon, and in the browser after hydration

#### Scenario: A skeleton under Reduce Motion

- **WHEN** a skeleton is drawn where the person asked for less motion
- **THEN** its fill is drawn at its whole size, nothing moves and no frame is asked for, on the web and on Photon

### Requirement: A refresh and a skeleton state their parts

`PullToRefresh` SHALL draw its spinner from `RefreshSpinner`, inside `RefreshSurface` where that states a look, over
`RefreshThreshold` of room, which SHALL also be what a release must pass. `Skeleton` SHALL draw each shape from its own
part (`Skeleton`, `SkeletonLine`, `SkeletonCircle`) under a band in `SkeletonGlint`. No component of the family SHALL
change what it says (its role, name, value or live region) for any look.

#### Scenario: A longer pull

- **WHEN** a theme states a refresh threshold of 80
- **THEN** the content can be pulled 80, rests at 80 while refreshing, and a release short of 80 asks for nothing

#### Scenario: A surface under the spinner

- **WHEN** a theme states a round surface of 40 for the refresh
- **THEN** the spinner stands in the middle of it, on the web and on Photon

### Requirement: The progress slot has a default that states the SDK's own looks in roles

`ProgressTheme.Default` SHALL state what the three components of its record drew before this change, each colour a role
of the theme in hand, and `PhotonTheme` SHALL answer it. A theme that answers no slot SHALL be drawn by it.

#### Scenario: Photon draws what it drew

- **WHEN** the variant matrix, the component parity fixture and the transpiled pins of the three components are produced
  under `PhotonTheme`
- **THEN** every cell that existed is byte for byte what it was

### Requirement: Material's progress is drawn from Material's tokens

`MaterialTheme` SHALL state the linear progress indicator from the token files of Compose's Material 3 at the version its
package names. Where the files state nothing and Compose's code does, the package SHALL take the code's number and say so.

#### Scenario: Material's bar

- **WHEN** a progress bar is drawn under `MaterialTheme`
- **THEN** its indicator and the rest of its track have the token file's height, colours and gap, with its stop
