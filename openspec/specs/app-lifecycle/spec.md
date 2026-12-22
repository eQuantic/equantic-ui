# app-lifecycle Specification

## Purpose
What a component hears when the app comes into view, leaves it, stops in the background and goes away: `IAppLifecycle` and its `AppLifecycleState`s, Flutter's `WidgetsBindingObserver`, reported by each target from its own facts through one relay that walks every state between two (#1566).

## Requirements

### Requirement: A component hears every state between two

`IAppLifecycle.Current` SHALL answer the state the app is in, `AppLifecycleState.Detached` until the first report.
`Subscribe` SHALL return an `IDisposable` whose listener hears, for each report, every state between the state the
app was in and the state reported, in the order `Resumed`, `Inactive`, `Hidden`, `Paused`, ending with the state
reported. `Detached` SHALL be reached through `Paused`, and from `Detached` the listener SHALL hear the state
reported and nothing before it. A report of the state the app is already in SHALL be heard by nobody. A disposed
listener SHALL hear nothing, also when it disposes from its own callback.

#### Scenario: A window minimized while in front

- **WHEN** the app is `Resumed` and the target reports `Hidden`
- **THEN** a listener hears `Inactive`, then `Hidden`, and `Current` is `Hidden`

#### Scenario: An app closed while in front

- **WHEN** the app is `Resumed` and the target reports `Detached`
- **THEN** a listener hears `Inactive`, `Hidden`, `Paused`, then `Detached`

#### Scenario: An app started out of view

- **WHEN** the app is `Detached` and the target reports `Hidden`
- **THEN** a listener hears `Hidden` alone, and never `Resumed`

### Requirement: The browser's walk is the C# walk

The web's `AppLifecycleRelay` SHALL answer `stepsBetween` as the C# `AppLifecycleRelay.StepsBetween` answers for
every pair of states, as `app-lifecycle.fixture.json`, written from the C#, records them.

#### Scenario: Every pair

- **WHEN** `app-lifecycle.spec.ts` asks the twin for every pair of states in the fixture
- **THEN** each answer equals the fixture's, and the fixture equals what the C# answers now

### Requirement: Each target reports from its own facts

The web SHALL report `Hidden` while the document is hidden, `Resumed` while it is visible and the window has the
focus, `Inactive` while it is visible without it, `Paused` when the page is frozen or kept in the back-forward cache,
and `Detached` when it is unloaded. Server rendering SHALL answer `Resumed` and hear nothing. A Windows window SHALL
report, once shown, `Hidden` while minimized or hidden, `Resumed` while activated and `Inactive` otherwise, and
`Detached` when destroyed. An Android activity SHALL report `Inactive` when started or paused, `Resumed` when
resumed, `Paused` when stopped, and `Detached` when destroyed, before its tree is unmounted, and only the
activity in front SHALL report: an activity a newer one has replaced says nothing. A macOS window SHALL report
`Hidden` while its window is miniaturized, its application hidden or its window occluded, `Resumed` while its
application is active and its window in view, `Inactive` otherwise, reading all four facts together at every
change, and `Detached` when its window closes or its application terminates, after which it says nothing. An iOS
scene SHALL report the state it connects in, `Resumed` when it becomes active, `Inactive` when it is about to
resign and when it is about to enter the foreground, `Paused` when it enters the background, and `Detached` when it
disconnects, and only the scene that connected last SHALL report: a scene a newer one has replaced says nothing. A
shell that does not report SHALL register no `IAppLifecycle`.

#### Scenario: A background tab

- **WHEN** a page in front becomes hidden and then visible with the focus
- **THEN** a listener hears `Inactive`, `Hidden`, then `Inactive`, `Resumed`

#### Scenario: A real window minimized and restored

- **WHEN** a Photon window on Windows is minimized and restored with the system's own commands and then closed
- **THEN** it is heard `Hidden` and then in view again, and it ends `Hidden`, `Paused`, `Detached`

#### Scenario: An Android app sent home and brought back

- **WHEN** the app in front is sent home, brought back, and left with back
- **THEN** it is heard `Inactive`, `Hidden`, `Paused`; then `Hidden`, `Inactive`, `Resumed`; then `Inactive`,
  `Hidden`, `Paused`, `Detached`

#### Scenario: An Android app backed out of and opened again at once

- **WHEN** the app in front is left with back and opened again before Android has stopped the old activity
- **THEN** it is heard `Inactive`, then `Resumed`, and the old activity's stop and destroy are heard by nobody

#### Scenario: Server rendering

- **WHEN** a page is rendered on the server
- **THEN** `Current` is `Resumed` and a listener hears nothing

#### Scenario: A real Mac window miniaturized, its application hidden and another application in front

- **WHEN** a Photon window on macOS is miniaturized and restored, its application hidden and shown, and another
  application is brought to the front, with the system's own calls, and then the window is closed
- **THEN** it is heard `Hidden` while miniaturized and again while hidden, in view again after each, `Inactive`
  when the other application has the front, and it ends `Hidden`, `Paused`, `Detached`; and the window and the
  process outlive the miniaturizing and the hiding

#### Scenario: A Mac application that quits

- **WHEN** the application of a Photon window on macOS terminates, as Command-Q does
- **THEN** it is heard `Hidden`, `Paused`, `Detached` before the process ends

#### Scenario: A Mac window that has not appeared

- **WHEN** a Photon window on macOS is ordered front and AppKit has not yet found it in view
- **THEN** nobody hears anything, and the first reading that finds the window in view is the state the app enters

#### Scenario: A late notification after a Mac window closed

- **WHEN** a Mac window has closed and its application then resigns as it quits
- **THEN** nobody hears anything: the app does not walk back up from `Detached`

#### Scenario: An iOS app sent home and brought back

- **WHEN** the app in front is sent home and then opened again
- **THEN** it is heard `Inactive`, `Hidden`, `Paused`; then `Hidden`, `Inactive`, `Resumed`

#### Scenario: An iOS scene replaced in the background

- **WHEN** the system connects a new scene after the old one entered the background, and disconnects the old one
  only after the new one is active
- **THEN** it is heard `Hidden`, `Inactive`, `Resumed`, and the old scene's disconnect is heard by nobody
