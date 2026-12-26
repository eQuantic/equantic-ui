- **2026-12-22 · A component's generic method loads in plain JavaScript, and imports no type parameter**: a
  component's `static List<T> Copy<T>(List<T> items)` was written `static copy<T>(items)` in plain JavaScript, a
  syntax error that kept the whole module from loading in the playground, and a local declared `List<T>` made the
  module import `T`, which the runtime's own `tsc` refuses. The emitter read what to import from the names a
  declaration states and took a parameter for a type, so one that has the name of a type of the app's brought that
  type in. Each name is asked of the model now, a property's type included, which was read by cutting its text. A
  method's type parameters are written by one rule for every kind of class. The Code component met it writing #1121.
  Leaving out every name the component declares as a parameter was measured too: in a file compiled alone, a method
  that means a type of that name loses its import. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-names`, `openspec/specs/transpiler-classes`), under
  [#2661](https://github.com/eQuantic/equantic-ui/issues/2661).
