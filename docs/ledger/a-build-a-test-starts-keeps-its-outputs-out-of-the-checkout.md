- **2026-12-09 · A build a test starts keeps every project's outputs out of the checkout**: a Bug under #2069
  ([#2011](https://github.com/eQuantic/equantic-ui/issues/2011)). The merge queue's macOS job once read the reference
  assembly of `src/eQuantic.UI.Primitives` while another build was still writing it (`CS0009`). The binary logs of 20
  local rounds under load showed why: `ReleaseContractTests` built a probe against `src/eQuantic.UI.Native.Engine`,
  which compiled the engine and the vocabulary into the checkout's own `obj` and `bin`, in the same second as another
  test's build, and nothing kept two of them from writing the same files. Every `dotnet` a test starts now runs with a
  recorder MSBuild imports into each project it builds, reading from the project's own evaluation where it keeps its
  outputs, and `ChildProcess.Dotnet` fails when one of them lies inside the checkout, naming the project and the path.
  It failed eleven cases on the tree before the fix. Those cases now hand the build `-p:ArtifactsPath=` with a folder of
  their own. The same job's failure on a test's own temporary projects is not explained by this and is kept as
  [#2094](https://github.com/eQuantic/equantic-ui/issues/2094). Proposed and archived through OpenSpec, with no
  requirement of the product moving.
