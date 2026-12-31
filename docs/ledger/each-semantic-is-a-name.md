- **2026-12-27 · Each .NET semantic is a name a page imports**: the third slice of #2339
  ([#3046](https://github.com/eQuantic/equantic-ui/issues/3046)). What gives transpiled code .NET's behaviour was one
  object, `$eq`, so the first call of any member brought every one, and hydration named what restores a value by a text
  (`'decimal'`) that the runtime looked up, so the core held every restorer. Each is now a function of its own
  (`$eq$num$dec`, `$eq$hydrate$decimal`), exported by one of twelve domains (`src/semantics/`), and a module imports the
  names its text calls. eqc reads them from that text in one place, where each strategy used to register its own and one
  that forgot shipped a module that threw on its first call (#1882), and a name no module of the served set exports fails
  the build. The core
  went from 215,091 to 184,812 bytes gzip.
