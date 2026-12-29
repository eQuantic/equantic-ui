# Design

Read at `e4d1ea181`, 2026-12-21. "Measured" was run; "read" was not.

## Prior art

**Flutter** has `MediaQuery.platformBrightnessOf(context)`, which "will cause the given context to rebuild any time that the `MediaQueryData.platformBrightness` property of the ancestor `MediaQuery` changes" [F1]. `MediaQuery` is an inherited model: `updateShouldNotifyDependent` compares aspect by aspect, so a widget that read the brightness rebuilds for it and one that read the size does not. The nearest theme's brightness is another function, `Theme.brightnessOf` [F2]. The app's choice is `MaterialApp.themeMode`, whose `ThemeMode.system` follows the platform [F3]. It costs an app that switches at run time a state of its own above `MaterialApp`, which every switch has to reach.

**.NET MAUI** answers in one place: `RequestedTheme => UserAppTheme != Unspecified ? UserAppTheme : PlatformAppTheme` [M1]. Setting `UserAppTheme` to `Unspecified` follows the platform again. A change is heard through `RequestedThemeChanged`, so each reader subscribes and unsubscribes.

**Blazor** has nothing for it: a code search of `dotnet/aspnetcore` finds `prefers-color-scheme` only in the developer error page.

**What this design takes:** Flutter's read that registers its reader, and MAUI's one rule for the answer. **What it does better:** the app needs no state above its root and no subscription, the choice outlives the page load on the web, and the server draws the visitor's choice from the first byte.

## Decisions

### D1. The context answers it, under a name that says whose it is

`ComponentContext.Theme` and `TextDirection` answer from the nearest one above. #1383 will let a part of the tree state its own mode, and a switch inside `CodeBlock`'s dark slab must still show the app's. So the member is `AppMode`, and a subtree's mode never reaches it. Content that has to follow the slab is a token or `Image.DarkSource`, which the target resolves where it stands.

### D2. Its readers are a list of their own

The theme, the density, the type scale and less motion share one list in `BuildOwner`, and nearly every component reads the theme. The route already has its own. Measured on the web runtime with the route standing in for the mode, on a page with a reader of it, a reader of the theme and a bystander:

| What changed | Its reader | Theme reader | Bystander | Lowered | DOM nodes kept |
|---|---|---|---|---|---|
| A value read apart | 1 build | 0 | 0 | 1 component | 4 of 4 |
| A value in the shared list | - | 1 build | 0 | not counted | not counted |
| A value read apart, with no reader | - | 0 | 0 | not counted | not counted |

### D3. The app's choice lives in one place per target

The rule everywhere: the app's choice, else the system's.

- **Photon:** `SystemSettingsFollower` holds the choice and the system's last read, and is the only writer of the host's mode. `PhotonOptions.Mode` is the choice an app starts with. `PhotonThemeController` keeps what was applied before a window exists and hands it over when it is attached.
- **Web:** one module holds the choice and the browser's answer. It reads the choice at load from the root's computed `color-scheme`, which is one keyword when the server painted a choice or a declared mode, and both when the page follows the system.

### D4. What null does in the browser

A page served with a declared or remembered mode carries a stylesheet with no rule for the system's mode, since that mode was decided. So following the system again writes `color-scheme: light dark` on the root, which every color reads, and keeps `data-theme` at the system's mode, which the themed images and tiles read. The cookie records `system`, so the server follows it over a declared mode on the next load.

### D5. The page itself can be the reader

A page builds with no position, so its context notes that it read the mode, and a change builds that page whole. Any other change asks the owners, which mark their readers and nothing else.

### D6. The server knows two of three answers

The visitor's choice and the declared mode it knows. A system's mode it does not, and it answers light, as it answers less motion. The switch of a first visit under a dark system is wrong until hydration; the colors never are. `Sec-CH-Prefers-Color-Scheme` closes that gap in Chromium only (MDN: Chrome 93, not Firefox or Safari) and asks for `Accept-CH`, `Critical-CH` and `Vary`. It can come later without touching this contract.

## Alternatives refused

- **`Subscribe` on the controller:** it leaves the plan's rule alone, but every switch subscribes, unsubscribes and keeps the state, and the issue asks that the app write nothing.
- **A node with a light arm and a dark arm, picked by the target:** right from the first byte with no build, but a switch becomes two controls, and the focus sits in the one that hides.
- **A nullable answer while the server does not know:** every reader handles a third case for one short moment. Density and less motion answer plainly and settle.
- **The mode in the shared list:** it builds every reader of the theme. This is the wrong variant the proof runs.

## Risks

- **A component picks a color by it.** The documentation says not to, and the guard holds the SDK's own libraries. An app that does pays a build per switch and a first paint in the wrong color.
- **The macOS shell** follows the system through the same follower since #1382, and the controller is attached to it as in the other three. Its window told the controller of each mode the system moved, so that the switch said what the frame drew: under this rule that would have been the app's choice, and the window would have missed the system's next change. It tells it nothing, and the switch reads the context.

## Sources

- [F1] `packages/flutter/lib/src/widgets/media_query.dart`, flutter/flutter `fd84ba6db8`
- [F2] `packages/flutter/lib/src/material/theme.dart`, stable
- [F3] `packages/flutter/lib/src/material/app.dart`, stable
- [M1] `src/Controls/src/Core/Application/Application.cs`, dotnet/maui `2e38b23609`
- MDN, `Sec-CH-Prefers-Color-Scheme`, and its browser-compat-data entry
