- **2026-12-14 · A named culture's format data is a file the shell links**: a Task under #2328
  ([#2292](https://github.com/eQuantic/equantic-ui/issues/2292)). A page in a named culture wrote that culture's
  `NumberFormatInfo` and `DateTimeFormatInfo` into every document, uncompressed. It is now
  `/_equantic/shell/culture.<name>.<hash>.js`, a deferred script in the head, fetched beside the modules and run before
  the boot module, answered `immutable` and compressed like the theme's data, whose script moves to the head beside it.
  Any instance of an app answers any culture's address, and one whose ICU data gives another hash answers its own file
  for the culture, never kept. The
  dashboard's documents, asked in English, are 1,874 bytes lighter each, and a page in pt-BR about 2 KB, the size of its
  file (2,042 bytes).
