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
activity in front SHALL report: an activity a newer one has replaced says nothing. A shell that does not
report SHALL register no `IAppLifecycle`.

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
