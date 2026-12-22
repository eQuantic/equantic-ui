# Tasks

## 1. iOS

- [x] 1.1 `AppleSceneLifecycle` and `AppleSceneActivation` in `eQuantic.UI.Native.Shell.Apple`, and the scene delegate
  reporting through `IosAppLifecycle.Scenes`: connect, become active, resign, enter the background, enter the
  foreground, disconnect. Verify: `AppleSceneLifecycleTests`, and a scene that is not the front one reporting
  (the guard removed) fails `ASceneReplacedInTheBackground_ReportsFromTheNewOne_AndTheOldOnesDisconnectIsNotHeard`
- [x] 1.2 `IosCapabilities` registers `IAppLifecycle` as the process's relay
- [x] 1.3 Verify against the real thing: `WalletMobile` in an iOS 27 simulator, sent home with Settings and brought
  back: heard `Inactive`, `Hidden`, `Paused`; then `Hidden`, `Inactive`, `Resumed`

## 2. macOS

- [x] 2.1 `MacWindowLifecycle` adds the four facts up, says nothing before the window first appears and nothing once
  closed. Verify: `MacWindowLifecycleTests`, and the miniaturized fact left out of the state, the closed guard and the
  appeared gate each fail them
- [x] 2.2 `MacLifecycleObserver` observes the application's activation, hiding and termination and the window's
  miniaturizing and occlusion, and `PhotonWindow.Lifecycle` is the relay it reports into. The window's loop ends when
  the window is gone, and no longer when it is hidden or miniaturized. Verify: `MacRealWindowLifecycleTests`, a real
  window in a process of its own, miniaturized, hidden and put behind another application by the system's own calls,
  and a real application quit as Command-Q does; each fails without the occlusion observer, the termination observer
  or the loop's fix (the miniaturize and deminiaturize notifications are redundant with the occlusion change and no
  case fails without them)
- [x] 2.3 `MacOSCapabilities` registers `IAppLifecycle` as the process's relay. Verify: `WalletMobile` as a window on
  the Mac, driven from outside: hidden, `Inactive`, `Hidden`; shown, `Inactive`, `Resumed`; Finder in front,
  `Inactive`; back in front, `Resumed`; minimized, `Inactive`, `Hidden`; restored, `Inactive`, `Resumed`; the process
  still running

## 3. The audit and the documentation

- [x] 3.1 The `WidgetsBindingObserver` row reads SAME, and its probe reads the iOS and macOS shells positively
- [x] 3.2 The wiki's Capabilities page, in its five languages: the shells' table, the sentence that said `null` gone,
  and a subsection under the mark of 0.2.0-preview.81
- [x] 3.3 One ledger entry under `docs/ledger/` citing #1566
