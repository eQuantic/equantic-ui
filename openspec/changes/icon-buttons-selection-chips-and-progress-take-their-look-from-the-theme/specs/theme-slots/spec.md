## ADDED Requirements

The icon button's and the chip's requirements (their tables by kind, the toggle's two looks, the colour between two,
their defaults and Material's recipes of the two) are delivered by the change
`an-icon-button-and-a-chip-take-their-look-from-the-theme` (#2997) and stated there. The checkbox's, the radio's, the
switch's and the slider's (their parts and conditions, the state layer, the handle by its centre, the slider's gap and
stop, the slot's default and Material's recipes of the four, and the form controls' modified requirements) are
delivered by the change `a-selection-control-takes-its-look-from-the-theme` (#2998) and stated there.

### Requirement: A progress bar's track is whole or what remains, and may end in a stop

`ProgressTheme.TrackExtent` SHALL be a `ProgressTrack`: `Whole`, the indicator drawn over the whole track, or
`Remaining`, the track drawn only past the indicator, `TrackGap` from it. A `Stop` part SHALL be drawn at the end of
a progress bar's track where a layer states its look.

#### Scenario: Material's bar at 40 percent

- **WHEN** a progress bar of 0.4 is drawn under `MaterialTheme`
- **THEN** its indicator and the rest of its track are two bars 4 apart, and a dot of 4 stands at the track's end

#### Scenario: Photon's bar

- **WHEN** the same bar is drawn under `PhotonTheme`
- **THEN** the indicator lies over one whole track, with no stop, byte for byte as before

### Requirement: A slot states a motion

A slot MAY hold a `MotionSpec`. `ProgressTheme.Sweep` SHALL state how long an indeterminate bar's sweep takes and
on which curve, and `ProgressTheme.Shimmer` a skeleton's glint, each crossing to the browser as every slot member
does.

#### Scenario: A slower sweep

- **WHEN** a theme states `Progress = new ProgressTheme { Sweep = new MotionSpec(2000, Curve.Standard) }`
- **THEN** an indeterminate bar's loop lasts 2000 ms on the web and on Photon, and in the browser after hydration

### Requirement: The progress slot has a default that states the SDK's own looks in roles

`ProgressTheme.Default` SHALL state what the three components of its record drew before this change, each colour a
role of the theme in hand, and `PhotonTheme` SHALL answer it. A theme that answers no slot SHALL be drawn by it.

#### Scenario: Photon draws what it drew

- **WHEN** the variant matrix, the component parity fixture and the transpiled pins of the three components are
  produced under `PhotonTheme`
- **THEN** every cell that existed is byte for byte what it was

### Requirement: Material's progress is drawn from Material's tokens

`MaterialTheme` SHALL state, from the token files of Compose's Material 3 at the version its package names, the
linear progress indicator, each part in each condition and state the files state. Where Compose's code departs from a
token, the package SHALL state the token and say so.

#### Scenario: Material's bar

- **WHEN** a progress bar is drawn under `MaterialTheme`
- **THEN** its indicator and the rest of its track are the token file's height, colours and gap, with its stop
