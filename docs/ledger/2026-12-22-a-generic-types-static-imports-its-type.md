- **2026-12-22 · A static member of a generic type is called through an import**: `Cache<string>.Hold(5)` was written
  `Cache.hold(5)` in a class's module that imported no `Cache`, so the page threw when the call ran and the build said
  nothing. The import was read from the shape of the receiver, a plain name, and each spelling it did not know was a
  page that threw: part of a namespace and a using alias before (#625), and a name with its type arguments now. How a
  type named in an expression is written and imported is one rule, `TypeReceiver`, by the symbol the model binds, and
  the three spellings ask it. It also corrects two names: `Math<int>` of an app's `Math<T>` is `Math$`, and a generic
  type nested in another, named by its short name, is `Owner$Kept`. A `[ServerOnly]` generic class named with its type
  arguments is refused with EQ2010, where it built. Letting the collector read a generic name's shape was measured
  too, and the last two names still threw. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-names`, `openspec/specs/client-boundary`), under
  [#2650](https://github.com/eQuantic/equantic-ui/issues/2650).
