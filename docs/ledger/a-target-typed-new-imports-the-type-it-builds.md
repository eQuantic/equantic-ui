- **2026-11-28 · A type a target-typed `new(...)` builds is imported**: a page that built a vocabulary record with a
  target-typed `new(...)`, as an argument in its tree or an element of a collection expression, wrote the type by its name
  and imported nothing, and hydrated into a `ReferenceError` while its server's HTML was right. Every construction that
  writes a twin's name now registers the type for the module's import, from the runtime or from its sibling module
  ([#1989](https://github.com/eQuantic/equantic-ui/issues/1989)). Proposed and archived through OpenSpec
  (`openspec/specs/module-imports`).
