# Proposal

Part of #1566, a User Story under #196 (Platform and lifecycle: app-state observers, a single media query, multiple
windows, embedded views, work hand-off). This change delivers it on the web, Windows and Android; the macOS and iOS
shells report nothing yet, and #1566 stays open for them.

## Why

A component cannot tell whether anyone sees it. A clock, a poll or an animation goes on in a background tab and
under a minimized window, a draft is not saved before a phone ends the process in the background, and nothing
refreshes what went stale while the app was away. Flutter answers with `WidgetsBindingObserver` and
`AppLifecycleListener`: five states, `resumed`, `inactive`, `hidden`, `paused` and `detached`, each heard in order.
`docs/FLUTTER-PARITY.md` lists the row as a GAP: the shells know these states, and nothing surfaces them.

## What Changes

- The vocabulary gains `AppLifecycleState` (Flutter's five states, in Flutter's order), the capability
  `IAppLifecycle` (`Current` and `Subscribe(onChanged)`, which returns an `IDisposable`, as `INetworkStatus` does)
  and `AppLifecycleRelay`, the one implementation a target reports into. `Report(state)` tells every listener each
  state between where the app was and where it is, in order (`StepsBetween`), and a state said twice once.
- The walk is Flutter's with one step better: from `Detached` the app enters the state reported and nothing before
  it. Flutter walks up from `detached`, so an app started behind another window hears `resumed` first, and a
  component that starts its work there starts it for a screen nobody saw.
- The web registers `IAppLifecycle` by name, `WebAppLifecycle`, the twin of the relay, fed by the document's
  visibility, the window's focus, `freeze` and `resume`, and `pagehide` and `pageshow` (`paused` in the
  back-forward cache, `detached` when unloaded). The twin is held to the C# walk by a fixture the C# writes.
- Server rendering registers an `IAppLifecycle` that answers `Resumed` and hears nothing, since the markup is
  rendered to be seen, as `INetworkStatus` answers online there.
- Windows: the window reports `WM_SHOWWINDOW`, `WM_SIZE` (minimized or restored), `WM_ACTIVATE` and `WM_DESTROY`
  into the process's relay, read together as Flutter's Windows embedder reads them. `PhotonWindow.Lifecycle` is the
  relay a window reports into.
- Android: `PhotonActivity` reports `OnStart` (inactive), `OnResume` (resumed), `OnPause` (inactive), `OnStop`
  (paused) and `OnDestroy` (detached, before the tree is unmounted) into the process's relay.
- The dashboard sample's `/clock` screen stops its clock while the page is out of view and counts the stops.
- The `WidgetsBindingObserver` row of `docs/FLUTTER-PARITY.md` moves from GAP to PARTIAL: SAME on the web, Windows
  and Android, and the Apple shells owed.

For a developer: a component takes `IAppLifecycle` through its constructor or `GetService`, subscribes in `OnMount`,
disposes in `OnUnmount`, and acts on the one state it cares about. On macOS and iOS the service resolves to `null`
until their shells report it.

## Capabilities

### New Capabilities

- `app-lifecycle`: what a component hears when the app comes into view, leaves it, stops and goes away, on each
  target.

## Impact

- **Public surface**: `eQuantic.UI.Primitives` adds `AppLifecycleState`, `IAppLifecycle` and `AppLifecycleRelay`;
  `eQuantic.UI.Native.Shell.Windows` adds `PhotonWindow.Lifecycle`; `eQuantic.UI.Native.Shell.Android` adds the
  `OnPause` override. Additions only, no break. The developer surface (MSBuild, configuration, templates) does not
  move.
- **Runtime**: `devices/app-lifecycle.ts` and its registration; `AppLifecycleRelay` is exported, as every Primitives
  class is. The served runtime grows by the twin.
- **Parts reached**: the vocabulary, the runtime, the server's absent capabilities, the Windows and Android shells,
  the dashboard sample, the parity audit and its pin, the wiki's Capabilities page in its five languages.
- **Principles followed**: 4 (written once: one relay, one walk, the web's twin held to it by a fixture), 5 (the
  states' names are Flutter's, which no target owns), 6 (Flutter's answer, then one step past it), 9 (a pin that
  fails, regenerated behind `EQ_UPDATE_APP_LIFECYCLE_FIXTURE`), 14 (the Apple gap is reported in the parity row and
  pinned, never worked around).
