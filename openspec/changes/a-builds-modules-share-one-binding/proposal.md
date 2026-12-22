# Proposal

Closes #2729, a Bug under the hunt's eighth part.

## Why

A cold build of an app that reaches 310 types of a package took ten seconds, six of them spent asking whether a function
reaches itself. The question is kept by compilation, and every module had a compilation of its own: the parser read each
file again, and its new tree took the place of the one the build's compilation held, which makes another compilation. So
every answer a build keeps by compilation or by symbol was found again for every module: the calls of each function,
whether a method writes its value, the fields of each struct, what an explicit implementation hands off.

Nothing it wrote was wrong, so no test saw it. The time grows with the modules times what each of them reaches.

## What Changes

- **A module is written from the tree the build's compilation holds**, where the text and the path are the ones the
  build read. No compilation is made for it, and what one module settled the next one takes.
- **The libraries' sources the SDK hands beside the app are bound together.** The app's compilation reads those
  libraries as assemblies and holds none of their files, and each was bound alone, in a compilation made at each
  question: 2,618 for `samples/SharedLibrary`, an app of eight files, of which 2,587 for the libraries'. They share one
  now, the app's with all of them beside its own files, so a library's file finds what another of its files keeps
  internal, as its own build does. The assembly built from those sources is referenced too, so that compilation keeps
  every one whose public types the sources declare out of a name's sight: an extension method, called with no type named,
  was found in both and bound to neither.
- **A text the build does not hold is bound as it was.** An editor's buffer in the design engine and a file outside the
  build keep a tree of their own, which takes the place of the project's file.
- **A file has one name in a build.** What the build lists and what it compiles are both named by the full path, so a
  folder handed as `./app` or with a `..` in it finds its trees.
- **A build says how many compilations it made for one file alone** (`AppBuild.CompilationsMade`): none, and the tests that
  hold a package's cost read it, since a count is the same on every machine and a time is not.

## Left out, and why

- **Not compiling the libraries' files in an app's build at all.** Their components become modules nothing bundles, and
  what the build takes from them is the strings their code reads. Leaving them out is a change of what eqc is handed,
  with its own proof.
- **Compiling modules side by side.** One compilation is safe to read from several threads, and the writers that turn a
  module into text are not. It is a change of its own, worth measuring once this one is in.
