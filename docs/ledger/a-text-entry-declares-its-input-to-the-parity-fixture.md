- **2026-11-29 · A text entry declares its typing to the parity fixture**: the web realizer's C# lowering of a
  `TextEntry` declared no `input` handler while its TypeScript twin installs one, and the parity spec filtered `input`
  out of an entry's events, so a twin that stopped wiring typing still passed. The server now declares an entry's
  `input` with nothing to run when it takes text, the spec compares it, and the fixture holds a field that takes text
  ([#1985](https://github.com/eQuantic/equantic-ui/issues/1985)). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
