- **2026-12-26 · A type is never read from a class's name**
  ([#3065](https://github.com/eQuantic/equantic-ui/issues/3065)). The set's build asked bun for `--keep-names` (#2195), and bun
  1.4.3 does nothing with it: of the 580 classes the set exports, 11 hold the name they were written with. A class over
  `IEquatable<decimal>` and `IEquatable<string>`, asked through a type parameter, was matched by the name of the value's class, so
  a decimal never reached its `Equals(decimal)`, and the specs passed because they run on the sources. eqc now writes on the class
  the test of each of its types, its own among them: the one `x is T` writes, or, for a class of the same assembly, the name
  its twin declares, so that no module imports a class to test for it. A value type of the vocabulary is told by its prototype, and a message
  names a component by the identity its class carries. The flag is gone, and a test reads the served set
  (`openspec/specs/served-runtime`, `openspec/specs/transpiler-expressions`).
