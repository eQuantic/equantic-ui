- **2026-12-27 · A served page is the same bytes on every host**: the theme's rules were written with
  `StringBuilder.AppendLine`, which ends a line as its host does, so a page served from Windows was 287 bytes larger and
  the stylesheet an app links, named by the hash of its text, had another name there
  ([#3043](https://github.com/eQuantic/equantic-ui/issues/3043)). A document's budget has a margin of 1%, and those bytes
  took a third of it on a small page, which passed on Linux and failed on Windows. The web realizer ends every line with
  `ServedText.Line` now, and the guard that kept the committed files free of the host's line end reads the projects that
  write what a server sends too, since on a Mac and on Linux no output shows the difference
  (`openspec/specs/served-document`).
