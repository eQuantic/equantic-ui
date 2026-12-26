- **2026-12-26 · A refused key is written as its type writes it**: a Bug under #2901
  ([#3037](https://github.com/eQuantic/equantic-ui/issues/3037)). A dictionary refused a key already there with .NET's words since
  #440, but the key inside them was JavaScript's: `Key: 1,2` for a tuple, `Key: deepBlue` for an enum, `0.1` on a Portuguese page.
  A dictionary is now told how its key is written where it is built, and where it crosses from the server, by the rule that writes
  the same value into a concatenation, and `ToDictionary` refuses through the dictionary's own `add`
  (`openspec/specs/runtime-dictionaries`).
