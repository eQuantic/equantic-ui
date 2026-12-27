# Proposal

Closes #1382, a sub-issue of feature #2450 (every value a design system varies is a theme value) in epic #1035. It is slice 3 of that feature's plan (`docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`), and it builds on #499, which gave every shell the `SystemSettings` record and the `SystemSettingsFollower`.

## Why

The macOS window reads the person's settings once, when it opens: light or dark, Increase Contrast and Reduce Motion. A change made in System Settings while the app runs reaches the window only when it opens again. iOS, Android and Windows follow every change since #499. And the macOS shell states a type scale of 1 on a reason that is not true ("macOS has no text size setting"): macOS has one, System Settings > Accessibility > Display > Text size, and whether an app can read it was never settled.

## What Changes

- **The macOS window follows the system while it runs.** When AppKit tells the window's content view its effective appearance changed, and when the workspace posts that its accessibility display options changed, the window reads the four settings again and hands them to the `SystemSettingsFollower`. A change of the mode or the contrast repaints and builds nothing; a change of Reduce Motion builds again the components that read `context.ReducedMotion`. A mode the app fixed is kept.
- **`PhotonWindow.Run` takes `ThemeMode? mode`, with no default**, null following the system, exactly as the Windows window's does since #499: a caller says whether the window follows. The macOS runner passes `PhotonOptions.Mode` as it is.
- **The window says when a change reached it**: `[photon] the system's settings reached the host (<appearance | display options>): <settings>`, as the Windows and Android shells do.
- **The text size is settled with its evidence.** macOS applies the setting to the apps System Settings lists (all Apple's) and to its own surfaces, and Apple documents no read and no announcement of it for any other app: AppKit has one, `preferredContentSizeCategory` and its notification, and keeps both out of the SDK's headers, which App Review's "only public APIs" rules out (design.md, D4). The shell keeps stating 1, the code and the spec now say why, and a private preference is not read in its place.
- **The observation of a notification by block** moves out of `MacLifecycleObserver` into one internal type that both the lifecycle and the new settings observer hold, each on its own notification center.

What an app's developer writes: nothing. What its person meets: a Photon app on a Mac turns dark, gains contrast and rests its motion the moment they switch the setting, as every AppKit app does.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `system-settings`: the macOS shell follows all four settings while the app runs, and states its type scale of 1 for the reason Apple's documentation gives.

## Impact

- **Public surface** (`eQuantic.UI.Native.Shell.MacOS`, experimental, `[EQX0001]`): `PhotonWindow.Run(VisualNode, IAppTheme, ThemeMode mode = ThemeMode.Light, int maxFrames = 0, …)` goes; `PhotonWindow.Run(VisualNode, IAppTheme, ThemeMode? mode, int maxFrames = 0, …)` replaces it, declared in `PublicAPI.Unshipped.feat-the-macos-window-follows-the-system.txt`. No other project's surface moves.
- **Developer surface:** nothing moves. No MSBuild property, configuration section or template parameter; `developer-surface.baseline.txt` is unchanged.
- **Break:** a window run by hand. `window.Run(root, theme, ThemeMode.Dark)` still fixes dark; `window.Run(root, theme)`, which drew light, no longer compiles. The one migration line: `window.Run(root, theme, ThemeMode.Light)` keeps a light window, and `window.Run(root, theme, mode: null)` follows the system. An app built with the SDK writes nothing: its runner calls the window.
- **Parts reached:** the macOS shell only (`PhotonWindow`, `PhotonContentView`, `MacSystemSettings`, `MacLifecycleObserver`, the runner, and a new internal settings observer) and its tests. eqc, the runtime, the web realizer, the other shells, the SDKs and the templates are not reached.
- **Principles:**
  - 1 and 3: the person's settings reach a Mac app with nothing written by its developer.
  - 6: Flutter's macOS embedder follows dark mode through an undocumented notification and hands two constants; this follows the documented hooks and hands all four.
  - 9: the documented mechanism over a private preference (D4), and an observer name read from AppKit's exports, which throws when missing, over a literal that would observe nothing silently.
  - 11: the block observation is one object both observers hold, not a second copy.
  - 13: the old `Run` goes, with nothing kept beside it.
  - It bends none.
