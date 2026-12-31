- **2026-12-30 · An iPhone app has its icon**: an app that states one was packaged without it, and the build said nothing
  ([#3393](https://github.com/eQuantic/equantic-ui/issues/3393)). The catalog was collected before the tool wrote it, so a
  build from nothing handed Apple's tool no file. And the manifest named `obj/eQuantic` where the disk had `obj/equantic`,
  the folder a family from Google Fonts makes first: a Mac takes them for one, and Apple's packaging compares the text. The
  files are collected after the tool now, and the manifest names the folder as the disk has it, so an `obj` from before
  works with no clean. `scripts/check-iphone-app.sh` builds the template's app from nothing and reads the icon in its bundle
  (`openspec/specs/app-icon`).
