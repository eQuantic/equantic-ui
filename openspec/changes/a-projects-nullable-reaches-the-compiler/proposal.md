# A project's Nullable reaches the compiler

## Why

eqc compiled every project with nullable annotations on, whatever the project file said (#3321). In C#, a `string` of a
project that sets no `<Nullable>` may be null, since that is the language's default and says nothing of nulls. Read with
annotations on, the same `string` says it is never null, so eqc wrote no guard where the text is printed, and a null one
showed `null` in the browser where .NET shows nothing. No diagnostic said so.

## What changes

- The SDK hands eqc each project's `Nullable`, beside its `DefineConstants` and its `Compile` items (#828): a `nullable: `
  line after the `symbols: ` one, for the app and for each project it references. An empty one is off, as C# reads it.
- The app's compilation, and the one of each referenced project, has the nullable context its project has.
- In a build where one project leaves annotations or warnings off, or a file turns annotations off itself, a text is
  believed to be there only where nothing can have left it null. C# warned nobody there of the nulls that code hands on, and
  reads them as texts in a project that has annotations on too, so a page wrote `null` for a text its library left null.
- A file a tool generated and an Entity Framework migration, which turn annotations off in every project, do not make a build
  such a one. What a generated file or a package compiled with annotations off answers is asked member by member.
- A service a component takes in a project with annotations off is refused where the browser cannot have it (EQ2116), as in one
  with them on, unless its default is null.
- **BREAKING** The marker a package of write-once C# carries (`EqSourceLibrary.marker`, #2207) holds the same line, and an
  app's build stops on one that does not: the package is packed again with this SDK.
- A host that hands no list (a test, a design tool) reads annotations as on, as every template's project has them.

## Prior art

- **.NET.** `Nullable` is an MSBuild property the C# compiler takes as `/nullable`, off where a project sets none. A
  `#nullable` directive in a file wins over it, which Roslyn reads by itself.
- **Blazor and MAUI** run the assembly the C# compiler wrote, so no second compiler can read the project otherwise.
- **Flutter.** Dart's null safety is sound and each library states its language version, which every tool that reads the
  library takes from the same place (`package_config.json`). That is the shape here: one file says it, for each project.

## Impact

- Affected specs: `referenced-projects`, `spreadsheet-formulas`, `transpiler-expressions`
- Affected code: `ProjectSources`, `ProjectCompilations`, `ProjectCompilationHelper`, `AppBuild` and `TextNullness` in
  `eQuantic.UI.Compiler`; `Sdk.targets` and `EqProjectSources.targets` in `eQuantic.UI.Sdk`; the pack of a source library
  in `Directory.Build.targets`
