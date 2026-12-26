- **2026-12-25 · What a library's base loads reaches the browser**: a Bug under #2901
  ([#2958](https://github.com/eQuantic/equantic-ui/issues/2958)). A row whose base class is in a class library was drawn
  by the server with what the base loaded and by the browser with its defaults, and the build said nothing: the generator
  that writes the hydration manifest reads the app's source, and the library is metadata to it. eqc reads the source of
  every project, so it now writes what the generator could not see in `_equantic/hydration.json`, and the server reads
  both (`openspec/specs/hydration-contract`). One rule describes both: it moved from the generator to `src/Shared`, with
  the refusals `EQ2114` and `EQ2117`, which a library's own file meets now. A plain class over a
  package's type with no source, a database context say, is asked where the browser's code names it, so one only the
  server uses builds with no mark, where #2552 refused it as it does a component or a record, where it is declared.
