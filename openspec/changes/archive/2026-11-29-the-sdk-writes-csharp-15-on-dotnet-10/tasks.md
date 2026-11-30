# Tasks

## 1. The compiler

- [x] 1.1 `Directory.Build.props` references `Microsoft.Net.Compilers.Toolset` 5.9.0 and sets `LangVersion` `preview` for the projects directly in `src/` and `tests/`
- [x] 1.2 The generators and the MSBuild tasks keep `latest`, the other projects that set it drop it
- [x] 1.3 The analyzers the build runs (PublicApiAnalyzers, the .NET analyzers, the generators) run under it

## 2. The runtime types

- [x] 2.1 `IUnion`, `UnionAttribute`, `IsClosedTypeAttribute` under `src/Shared/CSharp15/`, compiled internal by `EqCSharp15Types`
- [x] 2.2 No `PublicAPI` file moves, and `scripts/check-package-surface.cs` reads a packed contract package as before

## 3. The guard

- [x] 3.1 `ContractSurfaceLanguageTests` reads every API-declaring project's assembly from its `bin/`, knows the contract by its `eQuantic.Surface`, fails naming one not built, and asks `IsUnion` and `IsClosed`
- [x] 3.2 It names a public union, a public closed record and a protected union of a scratch assembly, and none of the internal ones
- [x] 3.3 A public union added to an icon pack fails it, and taken out it passes; an assembly moved out of its `bin/` fails it by name

## 4. The uses

- [x] 4.1 `ServerTopicAuthorization` is a union, read by a switch expression with no discard
- [x] 4.2 `UploadPlace` is a closed record hierarchy, read by a switch expression with no discard: a third case fails the build with CS8509
- [x] 4.3 `CodeKeymap` leaves a default out with a labeled `continue`; `CodeKeymapTwinTests` holds it on both sides

## 5. Proof

- [x] 5.1 The solution builds with no warning; Web, Server, Compiler, Native.Engine, the runtime and Conformance in full pass
- [x] 5.2 The dashboard and PhotonDesktop build
- [x] 5.3 A fresh clone restores and builds with nothing installed

## 6. Documentation

- [x] 6.1 CLAUDE.md's build section, the wiki's BuildFlow page in every language, the ledger entry
