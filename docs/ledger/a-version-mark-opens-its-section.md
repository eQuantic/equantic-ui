- **2026-12-21 · A version mark of the wiki is the first thing under its heading, and the only one in its section**:
  the documentation site gives a whole section to the last mark in it, wherever that mark sits, so a mark halfway
  down told a reader pinned to an older release that the text over it was not in theirs: `Canvas`, which ships since
  0.2.0-preview.46, read as new in 0.3.0-preview.2. Sixty-three marks sat that way in each of the five languages, on
  eighteen pages, and the rule that a mark goes on the line under its heading was already written. The new
  `WikiMarkPlaceTests` reads every page in every language and names each one by page, line and heading. A mark over
  text of its own release moved up, and what a later release added to a section is a subsection of its own, the older
  text left as it was. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`),
  [#2619](https://github.com/eQuantic/equantic-ui/issues/2619).
