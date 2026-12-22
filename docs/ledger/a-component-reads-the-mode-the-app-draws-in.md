- **2026-12-22 · A light and dark switch shows the mode the app is in, on every target**: `IThemeController.Mode` was a
  second answer to a question the frame already answers, and it was wrong in four places. On Photon it said light until
  the window attached the controller, after the app's components were built, and nothing told a component when it
  changed. On the server it ignored the name an app gave its theme cookie, and the page's colors never asked an app's
  own controller. It is gone, and a component reads `ComponentContext.AppMode`: the app's choice while it has one, the
  system's otherwise. Its readers are kept apart from the theme's, which are nearly every component, so a change of the
  mode builds the switch and nothing else, in the browser and on Photon, and the wrong variant, the mode among the
  frame's other values, fails on a theme's reader that builds. `IThemeController.Apply` takes null, which follows the
  system again. An app's choice stands until the app changes it, where Windows, and the Mac's window since
  [#1382](https://github.com/eQuantic/equantic-ui/issues/1382), dropped it at the system's next change.
  iOS and Android never attached the controller, so a mode an app applied there changed nothing on screen and the
  system alone decided; they draw it now ([#2614](https://github.com/eQuantic/equantic-ui/issues/2614)). `UseInitialThemeMode` takes a function of the request.
  No component the SDK ships reads the mode, and a test holds that. Proposed and archived through OpenSpec
  (`openspec/specs/system-settings`), [#2613](https://github.com/eQuantic/equantic-ui/issues/2613).
