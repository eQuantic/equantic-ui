- **2026-12-21 · A glyph a class library names is inlined as the app's own are**: a library's component that returned
  `Icon(LucideIcons.Hand)` built with nothing reported, and the page that placed it failed in the browser with
  `ReferenceError: LucideIcons is not defined`. eqc writes a pack's glyph from the initializer in the pack's source, and
  that source is in the app's compilation alone, while each referenced project is a compilation of its own that reads the
  pack from its assembly. The glyph's initializer is read from the app's compilation now. A first fix put the packs'
  sources in every project's compilation, and its review found what that cost: a type declared in a compilation's source is
  one eqc writes a module for, so a pack's helper method passed the fence that refuses it (EQ2004). A second review found
  the same silence one step in: a glyph made of a constant of its pack, `new("nod", NodPath)`, was written with the name of
  the pack's class. A constant is its value there now, and a glyph a pack computes is refused. A test bundles the page and
  compares the paths it draws with the pack's ([#2594](https://github.com/eQuantic/equantic-ui/issues/2594)).
