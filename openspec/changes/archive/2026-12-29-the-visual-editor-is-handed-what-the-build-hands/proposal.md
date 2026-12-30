# Proposal

Closes #3308 and #3307, two Bugs.

## Why

The design host compiles an app's C# itself, over the reference list a build wrote. eqc is handed more than that list: the
sources of the icon packs, whose glyphs are read where they are used, and those of each project and source library the app
references. The host was handed neither. A screen that named an icon of a pack, or a type of a class library beside the app,
showed "No component in this file" for a component that was there, with no word of what was missing.

What a page reached in the app's own files was cut short too: a static class of functions is a module a function and a nested
type a module of its own, and the host looked for a file that declared a type of the module's name.

A native frame is drawn from a copy of the C# in which each component is wrapped in a call that says its place. A call
after `?.` was wrapped where it stood, where no expression is, and the operation threw in place of an answer. A component made
by `new T()` was not on the frame's map.

## Prior art

- **Flutter** first. Its previewer and its analysis server read `package_config.json`, which `pub get` writes and the
  compiler reads: one file says where every package's source is, for the build and for the tools, so neither can be handed
  less than the other. That is the rule taken here: the host reads the response file the SDK wrote for eqc, by the code eqc reads
  it with. Dart has one shape of package and this SDK three (an icon pack, a source library, a project), and a native app's
  build runs no eqc and writes no response file, so there a package answers for itself, by its marker.
- Its inspector tells a widget of the app's from a package's (`_isLocalCreationLocation`, by the directories the tool hands
  it), and a click chooses the app's. Here a package's component carries no place at all, as the framework's own do not, and
  a project of the solution says its file.
- Its compiler writes the creation's place as an argument of the constructor (`track_widget_constructor_locations.dart`), so a
  guarded call needs nothing. A place here is on the call as well, which is what a person clicks, so the wrap goes around the
  whole guarded expression.
- **Roslyn's** own workspaces hand a tool each project as a compilation of its own. The host makes the same ones eqc does.
- **.NET MAUI** and **Blazor** have no editor that draws C# from its text.

## What Changes

- **The host is handed what the build hands eqc**: the icon packs' sources join the app's compilation, and each project and each
  source library is a compilation of its own, from the response file of the last build, or, for a native app, from the markers
  of the packages it references and the pack project its assembly was built in.
- **What is still missing is named** where the page names it, with the message the build gives. A list that is gone or cut short
  leaves the app open.
- **A server's roots hold for each path those lists carry**, and one is asked about before anything asks the disk for it.
- **A file is what its author left**: a library's is read as it is typed, and one that git, a formatter or an agent makes,
  renames or deletes is read so at the next question. What a library's source generator writes is taken from its assembly.
- **A page's script holds every module it reaches in the project's files**, and what the build refuses of a type it reaches in
  another file is said with that file, in place of a page that stops at a name nothing defines. What the build refuses of the
  page's own file is said too, where it read as no component.
- **A click on what a package's component drew** chooses the component the app made.
- **A call through `?.` is drawn with its place on the map**, and so is a component made as `new T()`. A frame that cannot be
  drawn answers with a reason.

## Impact

- `src/eQuantic.UI.Design`: `HandedSources`, `WrittenFiles`, `ReachedModules`, `GeneratedNames`, `DocumentDiagnostics` and `QuietEdit`,
  asked by `DesignSession`; `OriginRewriter`.
- `src/eQuantic.UI.Compiler`: `ProjectSources`, `ProjectGraph` and `ReferencedProject` take a question about each path, which eqc
  does not ask, and open their internals to the design engine. A marker that names a rooted path is refused by its spelling.
- `VisualNode.DesignOrigin.Stamp` answers null for null.
- `RealScreensTests` loses two of its three exceptions.
- `ModuleNames`, which the last change made public for the host's own index of files, is the compiler's own again: the host asks the
  compilation for the outermost type a module comes from, and the compiler for the module itself.
- No message of the protocol changes, and no app writes anything new.
- `openspec/specs/design-engine`
