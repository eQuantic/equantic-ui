# Proposal

Closes #2733, a sub-issue of #2736 (the bug sweep's part eight). It is of the family of #499, which gave the picture the person's settings, and of the theme's mode before it: the headless path does by hand a part of what the window does.

## Why

`--Eq:Photon:ScreenshotPath` draws an app's screen with no window, and it is what a CI step or a check against a design looks at. An app whose title bar is its own (`WindowChrome.Unified`) insets its toolbar with `SafeArea(…, SafeEdges.WindowControls)`, and the window tells its host where the controls are: the traffic lights at the start on a Mac, the caption buttons at the end on Windows. The headless path told its host nothing, on either shell. So the picture showed a toolbar that starts at the window's edge, where the real window has its controls. The README's own picture of the gallery shows it: its back and forward arrows stand where the traffic lights are.

## What Changes

- **One function per shell answers both insets for a `WindowChrome`**, `WindowInsets.Of`, and the window and the headless path both call it. The two numbers of each shell are written there once.
- **A culture the app applies as it starts is in the picture.** The window hands the culture's controller its host's repaint. The headless path handed none, so a component that applies a culture as it enters the tree was drawn in the one before.
- **What the window says and a picture does not is written beside the path, with its reason**, read property by property:

| The window sets | The picture |
|---|---|
| `SafeAreaInsets`, `WindowControlsInsets` | fixed here |
| the culture controller's repaint | fixed here |
| the theme controller's | the picture is told the mode and draws no mode the app applies later: #2613 changes that contract, and both paths with it |
| `Density`, `TextRasterizer`, `ImageLoader`, `IconRasterizer`, the settings, the boundary | already the window's |
| `Clipboard`, `SmoothScroll` | none: nobody presses or turns anything, and a build's run reads nobody's clipboard |
| `RenderScale` | none: the picture is one pixel to a dp |
| `RecycleFrames` | none: it saves a live app memory and draws nothing |

The controls themselves are not drawn: on a Mac they are the system's, on Windows the window's, and the picture leaves their room.

What an app's developer writes: nothing. What changes for them: a picture of a window with `WindowChrome.Unified` moves by those insets, and one a build compares is taken again.

## Prior art

- **Flutter** has no path of its own that draws an app with no window. `flutter screenshot` takes the picture from a running device ("Take a screenshot from a connected device", `flutter_tools/lib/src/commands/screenshot.dart`), so it has whatever insets that device's view has. A golden test draws through a `TestFlutterView`, whose `padding` "Defaults to the value provided by `FlutterView.padding`" and which a test replaces with a `FakeViewPadding` (`flutter_test/lib/src/window.dart`). In both, one object answers for the view's insets, and who draws does not decide them. Its macOS embedder reports no padding for a transparent title bar, so an app writes that inset by hand.
- **.NET MAUI** captures the live window too: `Screenshot.CaptureAsync` renders the active window's content (`Essentials/src/Screenshot/Screenshot.windows.cs`), so the insets are the window's.
- **Blazor** has no window and no picture.

This path exists because a build has no screen to open a window on, and that is kept. What it takes from both is that a view's insets have one answer. Here there is no live window to ask, so the answer is a function of the chrome, which the window asks as well.

## Capabilities

### New Capabilities

- `headless-screenshots`: the picture `--Eq:Photon:ScreenshotPath` draws has the window's layout.

### Modified Capabilities

None.

## Impact

- **Parts reached:** the macOS and the Windows shells. eqc, the runtime, the web realizer, the phone shells, the SDKs and the templates are not reached.
- **Public surface and developer surface:** nothing moves. `WindowInsets` is internal.
- **The README's pictures** of the gallery are taken again: their screen's files did not change, and what draws them did.
- **Principles:** 1 (the SDK resolves the platform's details), 11 (one concept is written once). It bends none.
