# Tasks

## 1. The vocabulary and the walk

- [x] 1.1 `AppLifecycleState`, `IAppLifecycle` and `AppLifecycleRelay` in `eQuantic.UI.Primitives`, one type per
  file, declared in the change's `PublicAPI.Unshipped` file
- [x] 1.2 The walk: every state between two reports in order, a state said twice heard once, from `Detached`
  straight into the state reported. Verify: `AppLifecycleRelayTests`, and the most plausible wrong walk (Flutter's,
  up from `detached`) fails `FromDetached_TheAppEntersTheStateReported_AndNothingBeforeIt`

## 2. The web and the server

- [x] 2.1 `WebAppLifecycle`, the twin of the relay, registered as `IAppLifecycle`, fed by visibility, focus, freeze
  and the back-forward cache; `AppLifecycleRelay` exported. Verify: `app-lifecycle.spec.ts`, and the same wrong walk
  in the twin fails it
- [x] 2.2 `app-lifecycle.fixture.json` written from the C# relay (`AppLifecycleFixtureTests`,
  `EQ_UPDATE_APP_LIFECYCLE_FIXTURE=1`). Verify: the wrong walk in the C# fails the pin
- [x] 2.3 Server rendering answers `Resumed` and hears nothing
- [x] 2.4 The dashboard's `/clock` screen stops its clock out of view. Verify: in a browser, the page hidden by the
  browser pane, the clock stopped and started again, the stops counted on the screen

## 3. The shells

- [x] 3.1 Windows: `WindowLifecycle` reads shown, minimized and activated together, and the window reports
  `WM_SHOWWINDOW`, `WM_SIZE`, `WM_ACTIVATE` and `WM_DESTROY`. Verify: `WindowLifecycleTests`, a real window minimized
  and restored by the system's own commands, and the window without its `WM_SIZE` report fails it
- [x] 3.2 Android: `PhotonActivity` reports start, resume, pause, stop and destroy. Verify: `WalletMobile` on an
  Android 15 emulator, home then back to the app then back out, heard as inactive, hidden, paused; hidden, inactive,
  resumed; inactive, hidden, paused, detached
- [x] 3.3 A component on the Photon host stops its clock at hidden and starts it again in view
  (`AppLifecycleOnThePhotonHostTests`)

## 4. The audit and the documentation

- [x] 4.1 The `WidgetsBindingObserver` row of `docs/FLUTTER-PARITY.md` reads PARTIAL, and its probe fails the day
  the iOS shell reports
- [x] 4.2 The wiki's Capabilities page, in its five languages: the capability's row, a section under the mark of
  0.2.0-preview.81, and the shells' table, which `WikiShellRealizationsTests` holds to the registrations
- [x] 4.3 One ledger entry under `docs/ledger/` citing #1566

The macOS and iOS shells report into the relay in a change of their own, written and proved on a Mac, under #1566,
which stays open for them.
