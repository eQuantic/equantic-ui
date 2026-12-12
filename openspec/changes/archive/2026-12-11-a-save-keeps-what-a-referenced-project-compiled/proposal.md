## Why

Once an app references a project, or a source package (#2207), every save of any page cost what compiling the referenced types costs: the served eqc compiled again, on every warm build, each type of a referenced project a module imports, though none of their files changed (#2224). The dashboard's save went from 285 ms to 968 ms once it referenced the formula package, and the macOS runner's edit-to-view measurement failed main at 2044 ms, which #2250 answered by taking the package off the dashboard until this lands. A save should cost what changed.

## What Changes

- A warm build keeps what it compiled each type of a referenced project to, as it keeps what each of the app's own files compiled to, and compiles a type again only when what the save changed is what its compile read. A save of a page that reaches no referenced type compiles none.
- The registrations of the app's container are read on every build, and a change to them (a lifetime changed inside a method's body, which no component's compile reads) compiles every file and every referenced type again: the module of a component that asks for a service holds what the registration says now.
- The dashboard's `/sheet` references the formula package again and calculates, under the same edit-to-view budget.

## Capabilities

### Modified Capabilities

- `hot-reload`: "A served eqc compiles again only the files a save can have changed" covers the types of the projects an app references, and a change to the container's registrations.

## Impact

- `src/eQuantic.UI.Compiler/Services/AppBuild.cs`, `ComponentCompiler.cs`, `Services/ServiceRegistrations.cs`; the compiler's API adds two counters, `AppBuild.ReferencedTypesWalked` and `ReferencedTypesCompiled` (a `tool` surface).
- `samples/DefaultUIDashboard` references `eQuantic.UI.Sheet.Formulas` again.
- Issue #2224, under #989.
