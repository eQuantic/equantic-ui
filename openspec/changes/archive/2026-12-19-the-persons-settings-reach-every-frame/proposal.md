# Proposal

Closes #499, a sub-issue of feature #2450 (every value a design system varies is a theme value) in epic #1035. It is slice 2 of that feature's plan (`docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`, decision M2), and #1382 (the macOS window follows the system while it runs) builds on it.

## Why

A person tells their system four things an app must honour: light or dark, more contrast, less motion and larger text. Each was wired into Photon shell by shell, and most were not. Measured on 2026-12-16 (design.md, "The start"):

- Less motion is read by the iOS shell alone, once, and never followed. The macOS, Android and Windows shells never read it.
- No shell reads the person's text size. The engine has grown every role by the system's factor since its first day, and nothing hands it one.
- The Windows shell reads no contrast.
- On Android a change of the font size rebuilds the activity, and the app's screen and state with it, because the generated launcher does not handle that change.
- The runtime asks the browser for reduced motion in five private places, and a component cannot ask at all: `ComponentContext` has no such member. A component that advances on `IClock` cannot rest when the person asked for less motion.

## What Changes

- **`SystemSettings`**, one record in the vocabulary: `Mode`, `Contrast`, `ReducedMotion` and `TypeScale`, every member `required`. A host that draws a frame is built with one, so a shell that leaves a setting out does not compile.
- **`PhotonHost.Settings`** is what a frame draws at. A shell assigns it, and the host asks for a frame only when it differs: a change of the mode or the contrast repaints and builds nothing, and a change of the motion setting or the text scale builds again the components that read it.
- **Every Photon shell states all four when it starts, and follows each one its platform announces:**
  - **iOS:** the mode, the contrast and the text size are traits, followed through one registration (the callback below iOS 17). Reduce Motion is followed through its notification.
  - **Android:** the mode and the font scale are configuration changes the activity handles itself, so a new font size no longer rebuilds it. The contrast keeps its listener. "Remove animations" is read from the animator's own switch and followed through its duration-scale listener.
  - **Windows:** the mode, the contrast, client-area animations and the text scale are read again whenever Windows says a setting changed.
  - **macOS:** states all four when the window opens, the motion setting included. Following them is #1382.
- **`context.ReducedMotion`**: a component reads the person's request for less motion where it reads the density. It is false on the server, the browser's answer after hydration, and the system's on Photon. A change builds its readers again.
- **The web asks once.** The runtime's five private reads of the media query become the frame's one, which follows the query's change event. A page hydrates with motion as the server wrote it and then settles to the browser's answer, as it does for the density.
- **The testers state it.** `PhotonTester` gains `contrast` and `reducedMotion`, `ComponentTester` gains `reducedMotion`, and a hydration test can state what the browser asks.
- **The dashboard sample's clock screen rests** under the setting, on the web and on Photon.

## Capabilities

### New Capabilities

- `system-settings`: the person's settings as one record, every host that draws at them, every shell that reads and follows them, and a component's read of less motion.

### Modified Capabilities

- `element-tree`: the frame values a position reads gain less motion.
- `native-app-lifecycle`: the generated Android launcher handles a change of the font scale itself.
- `component-testing`: both testers state the settings a component is drawn at.
- `hydration-contract`: a served page hydrates with motion as the server wrote it, then settles.

## Impact

- **Public surface:**
  - `eQuantic.UI.Primitives` (contract): `SystemSettings` and `ComponentContext.ReducedMotion` are new. `ComponentContext`'s constructor gains a last `reducedMotion`.
  - `eQuantic.UI.Native.Components` (experimental): `PhotonHost.Settings` and `SystemSettingsFollower` are new. `PhotonHost.Mode`, `.Contrast` and `.ReducedMotion` go, with the constructor's `mode` and `typeScale`. `PhotonRealizer.Realize` takes one `settings` where it took `mode`, `contrast`, `typeScale` and `reducedMotion`.
  - `eQuantic.UI.Native.Testing`, `eQuantic.UI.Testing`: the testers' new parameters.
  - `eQuantic.UI.Web`: `MarkupHost` gains `reducedMotion`.
  - Nothing outside C# moves: no MSBuild property, configuration section or template parameter.
- **Break:** a host built by hand. `new PhotonHost(root, theme, ThemeMode.Light, width, height)` becomes `new PhotonHost(root, theme, new SystemSettings { Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = 1 }, width, height)`, and `host.Mode = mode` becomes `host.Settings = host.Settings with { Mode = mode }`. An app built with the SDK writes nothing: its shell builds the host.
- **What an app's person meets:** a Photon app on iOS, Android or Windows now grows its text with the system's text size, each role up to the ceiling its theme states, and rests its motion when the system asks.
- **Parts reached:** the vocabulary and its element tree; Photon's host and realizer, the four shells and the generator of the Android launcher; the web realizer, the runtime and the boot; both testers; the dashboard sample. eqc is not reached: `context.ReducedMotion` is a property of a type the runtime already twins.
- **Principles:**
  - 1 and 3: the person's settings reach an app with nothing written by its developer.
  - 4: one read in the vocabulary, realized by every target.
  - 5: the record speaks no platform's words (`ReducedMotion` and `TypeScale`, never Dynamic Type, font scale or `prefers-reduced-motion`).
  - 9: `required` members fail the build where a comment asked each shell to remember.
  - 13: the three setters go, and nothing is kept beside the record.
  - It bends none.
