- **2026-12-14 · A place opens in the person's map**: `IMaps` opens the person's map searching for a text or on a
  labelled point, and every Photon shell registers it. Each shell composes its system's link: `bingmaps:` on Windows,
  `geo:` on Android, `maps.apple.com` on macOS and iOS. Windows and Android fall back to a map's web page where no map app
  claims the link, and the app's `OpenUrlPolicy` is not asked, since the shell composed the link. A shell's door to its
  system is now `SystemLinks`, shared by `UrlLauncher` and `MapLauncher`. Windows asks for an app id as well as a
  command, so a scheme an app from the Store claims (Maps, the new Outlook) is seen. An Android app always lists `geo` in
  its `queries`, and the server's render and the browser register an unavailable `IMaps`, so a page that takes one
  constructs on the web. Windows opened the Maps app, and the Android emulator handed Google Maps the exact `geo:` link. The iOS
  simulator and the Mac stay on [#916](https://github.com/eQuantic/equantic-ui/issues/916). Proposed and archived
  through OpenSpec (`openspec/specs/opening-links`).
