- **2026-12-10 · A component hears when the app is shown, hidden, paused and resumed**: `IAppLifecycle` reports
  where the app stands, as Flutter's five `AppLifecycleState`s, and `AppLifecycleRelay` walks every state between
  two reports, from `Detached` straight into the state reported, where Flutter says `resumed` first. The web reads
  the page's visibility, focus, freeze and back-forward cache; Windows the window shown, minimized, activated and
  destroyed; Android the activity's callbacks; server rendering answers `Resumed`. Measured on a real window
  minimized and restored, on an Android 15 emulator (home, back to the app, back out) and in a browser, where the
  dashboard's clock stops while the page is out of view. The macOS and iOS shells do not report yet
  ([#1566](https://github.com/eQuantic/equantic-ui/issues/1566)). Proposed and archived through OpenSpec
  (`openspec/specs/app-lifecycle`).
