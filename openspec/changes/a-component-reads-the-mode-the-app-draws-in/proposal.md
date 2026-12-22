# Proposal

Closes #2613 and #2614, a Bug each, both under #2498.

## Why

An app's light and dark switch shows the wrong mode.

- **On Photon (#2613)** `PhotonThemeController.Mode` answers light until the window attaches it, and the app's components are built before that. Nothing tells a component when the mode changes, so the switch stays wrong for the whole run.
- **On the web** the same happens after the first paint. Measured on `e4d1ea181`: a switch built light still says light after the system goes dark, and after another part of the app applies dark.
- **On iOS and Android (#2614)** the shells never attach the controller, so an app that applies a mode changes nothing on screen.

`IThemeController.Mode` is a second answer to a question the frame already answers. It is wrong in two more places, both on the server: it ignores the name the app gave its theme cookie, and the page's colors never ask an app's own controller, which the wiki offers for remembering a mode per request.

## What Changes

- **`ComponentContext.AppMode`** answers the mode the app draws in. A component that reads it builds again when it changes, and no other does.
- **`IThemeController.Mode` goes** (**BREAKING**). The controller keeps one member.
- **`IThemeController.Apply(ThemeMode? mode)`**: null ends the app's choice and follows the system again (**BREAKING** for whoever implements the interface).
- **An app's choice stands until the app changes it**, on every target. On Windows the system's next change replaced it.
- **iOS and Android obey the controller**, and keep the choice when the system's mode changes.
- **The server answers the mode from one place**, for the page's colors and for its components. `UseInitialThemeMode` gains an overload that takes a function of the request, which replaces registering a controller for that.

A switch, whole:

```csharp
public override VisualNode Build(ComponentContext context) =>
    new SegmentedControl(["Light", "Dark"], context.AppMode == ThemeMode.Dark ? 1 : 0,
        i => _theme?.Apply(i == 1 ? ThemeMode.Dark : ThemeMode.Light));
```

**Migration:** `themeController.Mode` in a build becomes `context.AppMode`. A field that kept the mode, and a read of it in a constructor, go. An app's own `IThemeController` that answered a mode per request becomes `UseInitialThemeMode(http => …)`.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `system-settings`: the context answers the app's mode, a change of it builds only its readers, an app's choice stands, null follows the system, the server answers from one place, and a color is never chosen by the mode.
- `element-tree`: a position reads the app's mode apart from the frame's other values.
- `hydration-contract`: a page hydrates in the mode the server answered, and its readers settle once.

## Impact

- **`eQuantic.UI.Primitives`** (contract): `ComponentContext.AppMode` and its constructor's `appMode`; `IThemeController` loses `Mode`, and `Apply` takes a nullable. `BuildOwner` and `ComponentElement` keep the readers.
- **`eQuantic.UI.Web`, `eQuantic.UI.Server`** (contract): the lowering's channels and the page's host carry the mode; `SsrThemeController` loses `Mode` and its constructor's arguments; the new `UseInitialThemeMode`.
- **`eQuantic.UI.Runtime`**: the twins, one module that answers the mode, and the controller.
- **Photon** (experimental): `SystemSettingsFollower` holds the app's choice, `PhotonThemeController` hands it over, and the four shells attach it. The testers take a mode.
- **`eQuantic.UI.Email`** and the icon's rasterizer answer light.
- **eqc:** nothing.
- **Docs:** `docs/design-systems/2450-…` §2.3, `docs/FLUTTER-PARITY.md`, the wiki in five languages (Upgrading included), and the company site if a sentence there no longer holds.

## Principles

- **"The SDK is self-aware":** the app writes a read and an apply, with no subscription and no platform code.
- **"No member survives to keep an old shape alive":** `Mode` goes rather than being kept in step.
- **"An instrument that fails beats one that warns":** a constructor that read the mode no longer compiles, and a test refuses a read in the SDK's own libraries.
- **It bends one:** the plan of #2450 says a component never asks which mode it is in. Edgar decided this on 2026-12-21, on the issue. The rule stays for every color.
