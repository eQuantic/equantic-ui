# Proposal

Closes #2729 and #2758, two Bugs under the hunt.

## Why

**Each module was bound again.** A cold build of an app that reaches 310 types of a package took ten seconds, six of
them spent asking whether a function reaches itself. The question is kept by compilation, and every module had a
compilation of its own: the parser read each file again, and its new tree took the place of the one the build's
compilation held, which makes another compilation. So every answer a build keeps by compilation or by symbol was found
again for every module: the calls of each function, whether a method writes its value, the fields of each struct, what
an explicit implementation hands off.

**And an app's build compiled three libraries for nothing.** The SDK handed eqc the sources of the components, the
charts and the spreadsheets beside the app's. Their types are the runtime's, so no page imports a module made of them,
and the bundle has none. What the build took from the pass was the SDK's own strings, found because one class of the
library names them. `samples/SharedLibrary`, an app of five files, compiled 134.

Nothing either wrote was wrong, so no test saw them. The time grows with the modules times what each of them reaches.

## What Changes

- **A module is written from the tree the build's compilation holds**, where the text and the path are the ones the
  build read. No compilation is made for it, and what one module settled the next one takes.
- **An app's build compiles the app's folder and no library of the SDK's.** eqc takes one source folder. The sources of
  the three libraries leave their packages, and what found them in an app's compilation leaves the compiler.
- **The SDK's own strings are handed as files.** `eQuantic.UI.Components` ships its `SdkResources*.resx` at
  `tools/strings/`, `Sdk.targets` hands that folder (`--library-strings`), and the catalogues carry each of them whole, as
  before. A folder with no `.resx` in it fails the build: every page would show the library's words by their keys.
- **A text the build does not hold is bound as it was.** An editor's buffer in the design engine and a file outside the
  build keep a tree of their own, which takes the place of the project's file.
- **A file has one name in a build.** What the build lists and what it compiles are both named by the full path, so a
  folder handed as `./app` or with a `..` in it finds its trees.
- **A build says how many compilations it made for one file alone** (`AppBuild.CompilationsMade`): none, and the tests that
  hold a package's cost read it, since a count is the same on every machine and a time is not.

A component of the app's own may now carry the name of one of the library's. The library's files were compiled beside
the app's, so an app that declared a `Badge` failed its build with EQ1005, which named a file inside a package.

A module of the app no longer imports a component of the library because it names a type of .NET's by the same word: a
class with a `List<T>` in it imported `./List`, which nothing read and the bundler dropped.

One thing a build writes does change. An app that links a resx's Designer file from outside its own folder, and from no
project it references, had every key of it shipped, because the build took the file for a library's. It ships the keys
its pages read now, as the app's other catalogues do.

## Left out, and why

- **The icon packs' sources.** A glyph a page names is inlined from the pack's source, so a pack still joins the app's
  compilation. It is scanned for its glyphs and none of its files becomes a module.
- **Compiling modules side by side.** One compilation is safe to read from several threads, and the writers that turn a
  module into text are not. It is a change of its own, worth measuring once this one is in.
