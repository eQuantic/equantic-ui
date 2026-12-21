- **2026-12-21 · A glyph a class library names is inlined as the app's own are**: a library's component that returned
  `Icon(LucideIcons.Hand)` built with nothing reported, and the page that placed it failed in the browser with
  `ReferenceError: LucideIcons is not defined`. eqc writes a pack's glyph from the initializer in the pack's source, and
  that source joined the app's compilation alone, while each referenced project is a compilation of its own that read the
  pack from its assembly. Every project's compilation holds the packs' trees now, parsed once and shared, and a warm
  build knows them from the project's own files: counted among those, they had every save of an app with a library and an
  icon pack load cold. A test bundles the page and compares the paths it draws with the pack's
  ([#2594](https://github.com/eQuantic/equantic-ui/issues/2594)).
