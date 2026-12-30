# Design

## Prior art

- **Flutter on the web** meets this as we do: Dart's compiler for development writes JavaScript modules, and a class's
  `extends` is read as its module is evaluated. It answers in two steps. The build
  (`dart-lang/build`, `builder_pkgs/build_web_compilers/lib/src/build_modules/meta_module.dart`, `_computeModules`) finds the
  strongly connected components of the libraries' imports and compiles each one to ONE module, named after its first library
  by name. Inside a module the compiler (`dart-lang/sdk`, `pkg/dev_compiler/lib/src/kernel/compiler.dart`,
  `_declareBeforeUse`) emits a class first when another class's `extends` names it.
- **.NET, and so Blazor**, has the order in the loader: the CLR loads a type's parent before the type
  (`dotnet/runtime`, `src/coreclr/vm/clsload.cpp`, `LoadApproxParentThrowing`: "Now load all dependencies of this class"),
  whatever was named first. **.NET MAUI** runs on the same loader.
- **What we do.** The build finds the same components Dart's does, and takes only the ones the order can break. It writes no
  merged module: each class keeps a file and a map of its own, and one file more says the order. A page then answers as .NET
  does, whichever type it names first.

## Decisions

### D1. The graph of the written modules decides

A writer knows what its module names, and not what reaches it. The order is a property of the whole graph, so it is asked
once every module is known: `ModuleFiles.Of` takes them all and answers the files. `AppBuild` wrote each module's file as it
met it, and writes them after the walk now.

### D2. A group is three kinds of file

For modules that import each other and hold a class with its base:

| File | Holds |
|---|---|
| `Shape.own.ts` | what `Shape.ts` held, with its map. Its base is imported from the base's own file, and every other module of the group from the order's |
| `Shape.order.ts` | `export * from` each member's own file, bases first. One a group, named after the first |
| `Shape.ts` | `import "./Shape.order"; export * from "./Shape.own";` |

Whoever imports `./Shape` imports it as before. Every way into the group goes by the order's file, whose imports are evaluated
in the order they are written. Inside the group a use that is not an `extends` goes through the order's file, which has no
code: the name is read when the code that uses it runs, and every class is there by then.

No name of a type holds a full stop, so no file of a group can take a module's name.

Rejected:

- **One module for the group**, as Dart's build has. Two texts with their imports, their maps and their positions would be
  joined by reading them back, a second writer of a module. The map of each class would have to be moved too.
- **An import of the base's module first, written by each emitter.** It orders two classes and not three: a base that makes
  two classes derived from it fails with either of them first.
- **`extends` read late** (`class extends (() => …)()`), or the class defined on its first use. It pays on every class for what
  a few have, and an `instanceof` would meet a class that is not there.

### D3. Only an `extends` counts

It is the one thing a module reads of another as it is evaluated. A constant is written where it is used, any other static
starts on its first use (`TypeInitializer`), and what a class says of itself is text. A test reads every static the library's
twins start with and holds that to be true.

So a base with `public static readonly Shape Unit = new Circle(1)` needs nothing of its own: the initializer runs when the
class is first used.

### D4. An import counts when a browser follows it

An app's module is TypeScript, and imports what an annotation names. bun leaves those imports out, so a base that names the
derived class as a type alone is no cycle, and written as a group it would have its page load a class it never uses. The
import lines are read first, which costs a scan of text; where they close a cycle with a class and its base in it, bun is
asked which of those imports are of a value (`Bun.Transpiler`, `trimUnusedImports`), by the process that bundles.

### D5. What is not written through it

The modules of the SDK's own library. They are committed, one file a type, read in review as source, and each is an entry the
runtime's manifest names. The pipeline that writes them already takes a derived class through the runtime's aggregator from
the module of its base (`TwinModules.Aggregated`), and the set is built from what is committed. Each of the 240 modules of the
served set loads with nothing loaded before it, which was measured first and which a test holds now. A referenced project's
modules and a source package's do go through it, with the app's.

## What a build that fails leaves

What it left before: the modules that compiled. They are written after the walk and before the build stops on its errors. The
one difference is a compiler that ends in an exception half way, which left the modules it had met and leaves none now.
