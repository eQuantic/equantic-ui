- **2026-12-26 · The typed catalogs write only the names they can hold whole**: `Vectors` and `Fonts` are
  generated C#, and a file's name goes into a comment or a literal of each. eqicon now writes both through one
  type, leaves out a file whose name it cannot write, saying so on one line, and keeps every build line that
  carries a path on one line ([#3036](https://github.com/eQuantic/equantic-ui/issues/3036),
  `openspec/specs/vector-catalog`, `openspec/specs/font-faces`).
