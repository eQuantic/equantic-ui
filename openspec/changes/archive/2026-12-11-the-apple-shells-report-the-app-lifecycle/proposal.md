# Proposal

Closes #1566, a User Story under #196 (Platform and lifecycle: app-state observers, a single media query, multiple
windows, embedded views, work hand-off). The web, Windows and Android shipped it in #2187; this change delivers the
Apple half, the macOS and iOS shells, and with it the `WidgetsBindingObserver` row of `docs/FLUTTER-PARITY.md` reads
SAME.

## Why

On a Mac and on an iPhone, `GetService<IAppLifecycle>()` answers `null`. A clock that stops when the app leaves view
stops on the web, on Windows and on Android, and goes on ticking under a miniaturized Mac window and in a phone's
background. The shells know these states, the Mac through the application's and the window's notifications, the
phone through its scene's callbacks, and nothing surfaces them.

## What Changes

- iOS: the scene delegate reports into the process's one relay, `IosAppLifecycle.Relay`, through
  `AppleSceneLifecycle`: the state the scene connects in, `DidBecomeActive` as `Resumed`, `WillResignActive` as
  `Inactive`, `DidEnterBackground` as `Paused` (the relay walks through `Hidden`), `WillEnterForeground` as
  `Inactive`, and `DidDisconnect` as `Detached`. Only the scene that connected last reports, as only the front
  activity does on Android: the system may disconnect a background scene and connect another, and the old one's
  disconnect must not take the app to `Detached` under the new one. The pause and resume of the display link stay.
- macOS: `PhotonWindow` observes the application's activation and hiding and the window's miniaturizing, occlusion and
  closing, and `MacWindowLifecycle` reads the four facts together, as `WindowLifecycle` reads a Windows window's
  three: `Hidden` while the window is miniaturized, the application hidden or the window occluded, `Resumed` while the
  application is active and the window in view, `Inactive` otherwise, and `Detached` when the window closes or the
  application terminates. Nothing is said before the window first appears in view, nor after `Detached`.
  `PhotonWindow.Lifecycle` is the relay a window reports into, as on Windows.
- macOS: the window's run loop ended whenever its application was hidden (Command-H), since a window is not visible
  then, and the process went with it. Found by driving a real window through a hide for this change; the loop now ends
  when the window is gone, not when it is out of sight.
- Both register `IAppLifecycle` in their capabilities, as the process's relay.
- `ObjC.Send` gains the four-pointer shape `addObserverForName:object:queue:usingBlock:` takes.
- The `WidgetsBindingObserver` row moves from PARTIAL to SAME and its probe reads the two Apple shells positively.
- The wiki's Capabilities page, in its five languages: the shells' table says `IAppLifecycle` is realized on macOS and
  iOS, the sentence that said it is `null` there goes, and a subsection under the mark of 0.2.0-preview.81 says what
  each Apple shell reads.

For a developer: nothing to write. A component that subscribes to `IAppLifecycle` in `OnMount` hears the Mac and the
iPhone as it hears every other target.

## Capabilities

### Modified Capabilities

- `app-lifecycle`: each target reports from its own facts, now including macOS and iOS.

## Impact

- **Public surface**: `eQuantic.UI.Native.Shell.Apple` adds `AppleSceneLifecycle`, `AppleSceneActivation` and the
  four-pointer `ObjC.Send`; `eQuantic.UI.Native.Shell.MacOS` adds `PhotonWindow.Lifecycle`. Additions only, no break,
  all under `[EQX0001]`. The developer surface (MSBuild, configuration, templates) does not move.
- **Parts reached**: the macOS and iOS shells, the shared Apple assembly, the parity audit and its pin, the wiki's
  Capabilities page in its five languages.
- **Principles followed**: 4 (written once: the walk stays in the relay, a shell only says where the app is), 8 (the
  macOS state is decided from AppKit's own facts, read together, never from one notification's name), 9 (a pin that
  fails: the parity probe reads both shells' code), 14 (the Android defect, a stale activity speaking after the new
  one, is closed on iOS before it happens).
