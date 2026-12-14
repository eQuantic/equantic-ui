# Design

## How Flutter solves it

Flutter's embedders read the platform's own notifications and report a state to `ServicesBinding`, which generates the
transitions between them. The macOS embedder reads the application's activation and hiding and the window's
miniaturizing and occlusion; the iOS embedder reads the scene's callbacks (`docs/FLUTTER-PARITY.md`, the
`WidgetsBindingObserver` row). This change does the same through the relay #2187 wrote: a shell only calls
`Report(state)`, the walk between states is the relay's.

## macOS: read the four facts together

AppKit says four things apart: the application became active or resigned, it was hidden or unhidden, the window was
miniaturized or restored, the window's occlusion changed. Each notification re-reads all four from AppKit as they are
at that moment (`isActive`, `isHidden`, `isMiniaturized`, `occlusionState`) and hands them to `MacWindowLifecycle`,
which adds them up. A fact patched in from one notification's name would be wrong whenever notifications arrive late,
twice or in the other order, and AppKit does post them in different orders for Command-H and for the yellow button.

A window can be covered by another while its application is active, so occlusion is its own fact, and an application
hidden also occludes its windows: either way the state is `Hidden`.

Nothing is said before the window first appears. AppKit answers an occlusion of "not visible" (the raw value 8192) for a
window it has not determined yet, and measured on a real window the app would open as `Hidden` and be in view a
moment later. The first reading that finds the window in view opens the app, as the first `WM_SHOWWINDOW` does on
Windows. An app that starts fully covered stays `Detached` until its window is first seen.

Measured on a real window, each observer removed in turn: without the occlusion change the app never appears; without
the application's termination notification Command-Q exits the process before the app's end is told; without the loop
reading a hidden application or a miniaturized window as still there, the process ends at the first hide or minimize.
The window's close needs no observer of its own: its loop ends and the run's end closes the lifecycle, and
`NSWindowWillClose` was observed too and told nothing sooner. And the miniaturize and deminiaturize notifications are
redundant on the macOS this was proved on, since a miniaturized window is also occluded and the occlusion change reads
the same four facts: no case fails without them. They stay because miniaturizing is one of the facts read and no
documentation promises that the notifications always come together.

`Detached` is final. The relay enters a state directly from `Detached`, so a notification that arrives after the window
closed (the application resigning as it quits) would walk the app back up. `MacWindowLifecycle` says nothing once it
closed, and the observer closes it as the run ends.

The notification names are read from AppKit's exported symbols (`AppKitNotifications.Symbol`), and a name AppKit does
not export throws where the observer is made: a literal spelled wrong would observe nothing and say so to nobody.

## iOS: one scene reports

The system may disconnect a scene in the background to reclaim memory and connect another when the person returns.
`AppleSceneLifecycle` lets the scene that connected last report, as `PhotonActivity.ReportLifecycle` lets the front
activity: the Android defect was an old activity's `onDestroy` arriving after the new one's `onResume`. A scene that
connects not yet attached (`UISceneActivationState.Unattached`) says nothing, and the callbacks that follow it say
where the app is.

`AppleSceneLifecycle` lives in `eQuantic.UI.Native.Shell.Apple`, beside what both Apple shells share, so what decides
the state is held by a test the suite can run: the iOS assembly targets `net10.0-ios`, which the suite cannot load.
`AppleSceneActivation` mirrors the raw values of `UISceneActivationState`, and the shell casts to it.
