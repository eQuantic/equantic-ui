Every build and test runs through the host's lock, exactly as `python3 scripts/one-build-at-a-time.py -- <command>`, with the `EQ_WIKI_DIR` of this delivery; a wait for another delivery's build is not a failure.

## 1. The measurement that could overturn D4, before any code

- [x] 1.1 With the owner at the Mac: move System Settings > Accessibility > Display > Text size to its largest, then, in a process that is not one of the apps the setting lists (a Swift probe compiled with `swiftc`, as design.md D1's), log `NSFont.preferredFont(forTextStyle: .body).pointSize`, Large Title's and Caption 2's, `FontSizeCategory` from `com.apple.universalaccess`, what AppKit's undeclared `NSApp.preferredContentSizeCategory` answers, and whether `NSApplicationPreferredContentSizeCategoryDidChangeNotification` reached an observer of the default centre while the slider moved; put the slider back. This is a measurement for the record: no code of the SDK calls the undeclared members (D4). Write the numbers into design.md, D4, with the date and the macOS build.
  - Partly measured on 2026-12-20 (design.md, D4, item 9): the values at `DEFAULT`, and that no process can move the slider (the domain refuses the write, and System Events sees no window of System Settings). The leg at the largest size was measured with the owner on 2026-12-21: `AX5`, and Body still 13.
- [x] 1.2 Check: Body still answers 13 at the largest setting. If it answers more, stop: D4 is revisited with the owner before group 3 (the read would be Body's preferred size over the HIG's 13), and nothing ships on a guess.

## 2. One observation of a notification by block, two centres

- [x] 2.1 Move `MacLifecycleObserver.Observe`, its token list, its `Notified` entry point and its disposal into one internal type of `eQuantic.UI.Native.Shell.MacOS` that is built with the notification center it observes, keeps the names AppKit exports (`AppKitNotifications.Symbol`) and throws on a name AppKit does not export.
- [x] 2.2 `MacLifecycleObserver` holds one on the default centre; its behaviour does not change.
- [x] 2.3 Check: `MacWindowLifecycleTests` and `MacRealWindowLifecycleTests` pass unchanged (`dotnet test tests/eQuantic.UI.Native.Engine.Tests --filter "FullyQualifiedName~MacWindowLifecycle|FullyQualifiedName~MacRealWindowLifecycle"`), on this Mac.

## 3. The macOS window follows the system

- [x] 3.1 `PhotonContentView` overrides `viewDidChangeEffectiveAppearance` (`v@:`) and calls an internal static callback, as `setFrameSize:` calls `OnResized`.
- [x] 3.2 `MacSettingsObserver` (internal, `IDisposable`): built with the action to run, it observes `NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification` on `NSWorkspace.sharedWorkspace.notificationCenter`, delivered on `NSOperationQueue.mainQueue`, through the type of 2.1, and sets the content view's appearance callback; `Dispose` removes both.
- [x] 3.3 `PhotonWindow.Run` takes `ThemeMode? mode` with no default (null follows the system), reads the system once through an internal read that defaults to `MacSystemSettings.Read` (the seam a test replaces, since no process can switch Increase Contrast or Reduce Motion), lays the app's mode over it, builds the host, a `SystemSettingsFollower` with `followsMode: mode is null`, and a `MacSettingsObserver` whose action is `follower.Follow(read())`, disposed with the run. The theme controller attaches with the mode the host drew first.
- [x] 3.4 When a read changed the host's settings, the window writes `[photon] the system's settings reached the host (<appearance | display options>): <settings>`, and nothing when it did not.
- [x] 3.5 `MacOSPhotonRunner` passes `options.Mode` as it is. `MacSystemSettings.Read`'s comment and summary state D4's reason for the type scale of 1, and its "#1382 will" paragraph goes.
- [x] 3.6 `PublicAPI.Unshipped.feat-the-macos-window-follows-the-system.txt` in the macOS shell: the old `Run` as `*REMOVED*`, the new one. Fix every caller (`MacLifecycleWindowHost` passes `ThemeMode.Light`).
- [x] 3.7 A real-window test, `MacSettingsWindowTests`, on the model of `MacRealWindowLifecycleTests`: a child process, `MacSettingsWindowHost`, runs a real `PhotonWindow` over a component that records each build's `context.ReducedMotion`, and prints what it saw. Cases, one run each:
  - the window follows the mode; the child assigns `NSApp.appearance` to the other of aqua and dark aqua: the host's settings read that mode, the host asked for a frame, and the reader did not build again (the real read, no seam);
  - the app fixed `ThemeMode.Light`, the child assigns dark aqua: the host's settings still read light;
  - the read is replaced to answer less motion, and the child posts the notification on the workspace's centre: the reader builds again and reads true, and the line of 3.4 names `display options`;
  - the same post on the DEFAULT centre: the reader did not build again and no line was written;
  - with no window, the observer on a centre of its own and the post from another thread: the reaction runs on the main thread (D2 says why a centre apart).
- [x] 3.8 Prove it as `docs/PROVING.md` says: each case fails with the observer removed, and the workspace cases fail with the most plausible wrong observer, one registered on the default centre (where `MacLifecycleObserver` observes). Write both results here.
  - Measured on 2026-12-20, macOS 27.2.1 (26B131), the system in dark mode. The appearance cases switch the app's appearance to the other of aqua and dark aqua than the one it opened in, and the fixed case fixes the mode it opened in, so neither depends on the Mac's mode (the first version assigned aqua before the window opened, and on a dark Mac the window still opened dark).
  - With the observer removed (`MacSettingsObserver` registering nothing): 3 of the 4 fail, the mode case (the host stays `Dark`), the fixed case (no read after the change) and the workspace case (no build after the post). The default-centre case passes, as it must: it asserts that nothing happens, and it exists for the wrong observer.
  - With the workspace observer on the DEFAULT centre: 2 of the 4 fail, the workspace case (no build) and the default-centre case (a read after the post).
  - With `followsMode: true` instead of `mode is null`: the fixed case fails, the other three pass.
  - Measured on 2026-12-22 on 8e24a54cd, where the workspace case posts from another thread and the appearance case reads the app's theme controller. As shipped, 5 of 5 pass. With the main queue taken out of the registration, 1 of 5 fails, the post from another thread. With the line that hands the mode to the theme controller taken out, 1 of 5 fails, the appearance case.
- [x] 3.9 Check: `dotnet test tests/eQuantic.UI.Native.Engine.Tests`, whole, on this Mac; then `dotnet build samples/PhotonDesktop` and a run with `--Photon:MaxFrames 30`, which still logs `settings at start` with the system's mode.
  - 2026-12-20: the whole project, 6,033 passed, 69 skipped, 3 failed: the three `MacRealWindowLifecycleTests`, each at its one-minute deadline with "silent: locked=True asleep=False … occlusion=8192", the screen locked from before the run (the session's `CGSSessionScreenIsLocked` read 1 at 20:32Z; pmset's last "Display is turned on" is 19:46:24Z, and it logs no lock). The same three passed on this code at about 20:10Z (task 2.3's run: every lifecycle case passed, 22 of them, beside the settings cases); run again with the screen unlocked. `samples/PhotonDesktop` builds (0 warnings) and `--Photon:MaxFrames 30` logs `settings at start: SystemSettings { Mode = Dark, … }` on this Mac in dark mode, then `frames presented: 32`.

  - 2026-12-22, on 8e24a54cd: the whole project, 6,051 passed, 69 skipped, 3 failed, the same three at their one-minute deadline with "silent: locked=True asleep=True ... occlusion=8192". The run was at 05:05Z and the display had been off since 01:56:10Z (`pmset -g log`), so no window could come into view.

## 4. The person's check, against the real System Settings

- [x] 4.1 Run `samples/PhotonDesktop` from a terminal and leave it on a screen of the Studio.
- [x] 4.2 The owner switches, one at a time and back, System Settings > Appearance (Light, Dark), Accessibility > Display > Increase contrast, and Reduce motion. Each switch must write one `the system's settings reached the host` line naming the new value (`Mode`, `Contrast = More`, `ReducedMotion = True`), and the screen and its state stay as they were.
  - 2026-12-21, macOS 27.3 (26C62): every switch wrote its line (design.md, D1). The same screen before and after, by photograph; a scrolled position was not read.
- [x] 4.3 The owner moves Text size: no line is written and the type scale stays 1 (D4).
- [x] 4.4 Check: the lines, the macOS build and the date are written into design.md beside D1 and D2; a switch that wrote no line is a defect of group 3, not a note.

## 5. Documentation

- [x] 5.1 The wiki, on a branch named `feat/the-macos-window-follows-the-system`, in English, Portuguese, Spanish, French and German: `Photon.md`'s table row for macOS (the type scale's reason, D4) and its line "Following them while the app runs is #1382" (now: the window follows all four, through the content view's appearance and the workspace's notification); `Upgrading.md`'s entry under the next release's mark for `PhotonWindow.Run`'s `ThemeMode? mode`.
- [x] 5.2 `docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`: section 5's line on the text size on macOS and open question 5, answered by D4 with its sources.
- [x] 5.3 `docs/FLUTTER-PARITY.md`, the `MediaQueryData` row: macOS follows all four, where Flutter's macOS embedder hands a constant text scale and no contrast or motion.
- [x] 5.4 One entry for the ledger, a file of its own under `docs/ledger/`, citing #1382.
- [x] 5.5 Check: the docs guards with `EQ_WIKI_DIR` at a worktree of the wiki's branch (`dotnet test tests/eQuantic.UI.Web.Tests --filter "FullyQualifiedName~Wiki|FullyQualifiedName~Ledger|FullyQualifiedName~Docs"`), and `./scripts/check-openspec.sh`.

## 6. Before the pull request

- [x] 6.1 `openspec archive the-macos-window-follows-the-system --yes`, so `openspec/specs/system-settings` says what the code does.
- [x] 6.2 Check: `dotnet test tests/eQuantic.UI.Native.Engine.Tests` whole after the last merge from `main`, and `./scripts/check-openspec.sh`.
  - 2026-12-22, on 7ba8c464a, merged with `main` at 08c624092: 6,161 passed, 69 skipped, 3 failed, the same three window tests as in 3.9 and with the same words. The display was still off from 01:56:10Z and the session locked, and the five cases of this change passed in that run. The three passed on the same build with the session unlocked, at 11:07Z the same day, beside the five cases of this change: 8 passed, 0 failed. `./scripts/check-openspec.sh`: 146 validated, 0 failed.
