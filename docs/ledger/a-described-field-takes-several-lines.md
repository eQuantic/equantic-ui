- **2026-12-24 · A described field holds several lines**: a User Story under #190
  ([#2836](https://github.com/eQuantic/equantic-ui/issues/2836)). `TextEntry` took `lines` and `TextInput` and `FormInput`
  did not, so a message with a title and an error was drawn by hand around a bare entry. Both take `lines:` now: the box is a
  field of one line and the lines after its first, the first line stands where that field has its text, and the leading node,
  the affixes and the trailing node stand beside it. `HtmlRenderer` writes the first line break a parser drops from a
  `textarea` and a `pre`, which a value that began with an empty line lost in the server's page. What is typed in several
  lines on Photon is #2925. Proposed and archived through OpenSpec (`openspec/specs/text-entry`).
