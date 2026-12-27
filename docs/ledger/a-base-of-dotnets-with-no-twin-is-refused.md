- **2026-12-27 · A class over one of .NET's own is refused at its line, and `EventArgs` is no base in the browser**: `class Held :
  List<int>` was written over an import of `./List`, a module nobody writes, so eqc said nothing and the bundler stopped the
  build naming a generated file ([#3099](https://github.com/eQuantic/equantic-ui/issues/3099)). The rule that refuses a base the
  browser has nothing of asked whether it was a package's, and asks what the runtime has a twin of now. A base that gives its
  heir nothing, which is read from the class, is written as none, so an event carries a class over `EventArgs` as .NET writes
  one. A test derives a class from every class of .NET's a class can derive from (`openspec/specs/client-boundary`).
