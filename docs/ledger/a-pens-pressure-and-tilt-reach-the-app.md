- **2026-12-28 · A pen's pressure and tilt reach the app, on the web and on Windows**: a pointer event said a pen was a
  pen and nothing of how it was held. `PointerEvent.Stylus` says its pressure, how far and which way it leans, and its
  twist, in one unit on every target. What a device does not give is null: only Windows tells that from a 0, and a
  browser makes up half a pressure for a mouse, which reads nothing here. The rule that turns a lean along two axes into
  one is C# both targets run. A synthetic pen proves it on a real window and in a real Chrome. Android, iOS and macOS
  are [#3266](https://github.com/eQuantic/equantic-ui/issues/3266)
  ([#3265](https://github.com/eQuantic/equantic-ui/issues/3265)). Proposed and archived through OpenSpec
  (`openspec/specs/raw-pointer`).
