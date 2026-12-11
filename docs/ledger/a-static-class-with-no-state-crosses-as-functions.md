- **2026-12-11 · A static class that holds no state crosses as functions, and a page imports the factories it calls**: the first
  of four changes under #2196 ([#2196](https://github.com/eQuantic/equantic-ui/issues/2196), under #2194 and the 1.0 epic
  #898). A static class with no static field, property, event, static constructor or type parameter is written as one module
  per method and per `const`, exporting `Class$member` (`UI$button`), and every call, method group, extension call and bare
  constant read the bound tree shows imports the function it names. The rule reaches the SDK's 25 such classes (`UI`,
  `ChartsUI`, `SpreadsheetsUI` and the engines' helpers among them), the app's generated `AppUI`, a referenced project's and
  the app's own, and is read from the class's symbol, from an assembly's metadata too, where a reference shows public members
  only. On the dashboard sample every page's first load went from four modules to three (the `/azulejo` page from six to three),
  and no chunk imports every app component; the served runtime grew by 1,867 bytes raw and 770 gzip, one header and one barrel
  line for each function, until the module set of the next change takes the library out of it. Proposed and archived through
  OpenSpec, with the runtime's budget recorded.
