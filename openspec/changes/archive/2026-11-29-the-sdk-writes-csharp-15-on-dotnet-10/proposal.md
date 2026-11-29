# Proposal

Closes #2018, a Task under #160.

## Why

The SDK's own code could not use C# 15 (unions, closed hierarchies, labeled jumps), though eqc already reads all
three in an app's code: the .NET 10 SDK's compiler does not know them, and the owner decided (2026-11-29) to stay on
.NET 10, with no .NET 11 SDK and no `net11.0` target, and to make nobody who uses or contributes to the SDK install
anything. Measured on SDK 10.0.101: `Microsoft.Net.Compilers.Toolset` 5.9.0 with `LangVersion` `preview` builds the
three with no warning, given three runtime types .NET 10 does not declare; 5.12.0 does not load on the .NET 10 SDK's
MSBuild, and 5.6.0 does not know the features.

## What Changes

- **The compiler.** `Directory.Build.props` references `Microsoft.Net.Compilers.Toolset` 5.9.0, `PrivateAssets="all"`,
  and sets `LangVersion` to `preview`, for the SDK's own projects: a project whose folder sits directly in `src/` or
  `tests/`. The samples, the templates' apps and `tools/` keep the .NET SDK's compiler and C# 14. The two source
  generators and the MSBuild tasks, which run inside an app's compiler or MSBuild, keep `latest`. The eighteen other
  projects that set `latest` drop it.
- **The runtime types.** `IUnion`, `UnionAttribute` and `IsClosedTypeAttribute`, one file each under
  `src/Shared/CSharp15/`, compiled internal into a project that sets `EqCSharp15Types` (`Directory.Build.targets`).
- **The guard.** `ContractSurfaceLanguageTests` fails when a type an app can see in a contract assembly is a union
  or a closed type, read through Roslyn's `ITypeSymbol.IsUnion` and `IsClosed`. It reads EVERY project of `src/` that
  declares a public API from its own `bin/`, the native track aside, knows the contract ones by the `eQuantic.Surface`
  each assembly says, and fails naming one that was not built. The web suite's project builds them all, derived from
  the tree (`ReferenceOutputAssembly="false"`), so CI's web group, which builds that project alone, reads them too.
- **The uses.** The server's answer to a subscription is a union (`ServerTopicAuthorization`), an upload's place a
  closed record hierarchy (`UploadPlace`) its reader matches with a switch expression that names every case, and the code engine's keymap leaves a default out with a labeled
  `continue` where a flag did it; the engine is transpiled, and a twin test holds the keymap with an app's bindings.

Nothing a developer writes moves: the global.json, the targets, CI and the session hook stay as they are, no public
type is added, and no `PublicAPI` file nor the developer surface baseline moves. An IDE whose Roslyn is older than
5.9 may underline the SDK's own C# 15 while the build passes.

## Impact

- `Directory.Build.props`, `Directory.Build.targets`, `src/Shared/CSharp15/`, twenty-one project files.
- `src/eQuantic.UI.Server`: `ServerTopicAuthorization`, `ServerEventsEndpoints`, `UploadPlace`, `UploadStore`,
  `UploadProtocol`.
- `src/eQuantic.UI.Code`: `CodeKeymap`, and its committed twin `src/eQuantic.UI.Runtime/src/shared/components/CodeKeymap.ts`
  (`EQ_UPDATE_TRANSPILED=1`: the flag goes, the loop takes the label `eachDefault`).
- `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/build-the-sdk-writes-csharp-15-on-dotnet-10.json`: the served
  runtime is 1 byte smaller gzipped.
- `src/eQuantic.UI.Compiler/packages.lock.json`, `src/eQuantic.Build/packages.lock.json`: the toolset's entry.
- `tests/eQuantic.UI.Web.Tests/ContractSurfaceLanguageTests` and the suite's project file, `tests/eQuantic.UI.Conformance.Tests/CodeKeymapTwinTests`.
- `openspec/specs/release-contract`: "The contract's public surface is C# 14's".

Rules of `docs/PRINCIPLES.md` followed: the mechanism .NET already has (a compiler package from restore, never a
second SDK), an instrument that fails, and decisions read from the semantic model (`IsUnion`, `IsClosed`).
