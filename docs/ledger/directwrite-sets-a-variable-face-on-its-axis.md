- **2026-12-09 · Windows sets a shipped variable face at the weight on its axis**: the Windows half of a Feature
  ([#1061](https://github.com/eQuantic/equantic-ui/issues/1061)). A variable file a theme ships was drawn by DirectWrite
  at its default instance for every weight, where the web and, since #1101, the Apple shell set each weight on its
  `wght` axis. `DirectWriteTextService` now sets the axis of a variable file's text format
  (`IDWriteTextFormat3::SetFontAxisValues`) at the weight asked, clamped to the file's range, and the Windows tests
  read the Mac's table of widths along the axis. Measured on Windows 11: without the axis five of six weights drew
  at the default; asked for the file's own instance or for the weight, the widths and the coverage are the same once
  the axis is set, so nothing more is asked of DirectWrite. Android's half stays open on #1061.
