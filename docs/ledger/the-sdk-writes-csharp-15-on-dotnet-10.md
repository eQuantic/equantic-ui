- **2026-11-29 · The SDK's own code is written in C# 15, on .NET 10**: the projects directly in `src/` and `tests/`
  compile with `Microsoft.Net.Compilers.Toolset` 5.9.0 from restore and `LangVersion` `preview`, with `global.json`,
  the targets and CI unmoved, while the samples, the templates and `tools/` keep the .NET SDK's C# 14. The three
  types C# 15 asks of the runtime are compiled in, internal, where a project sets `EqCSharp15Types`, and
  `ContractSurfaceLanguageTests` fails on a union or a closed type an app could see in a contract assembly. The
  server's subscription answer is a union, an upload's place a closed hierarchy, and the code engine's keymap drops a
  flag for a labeled `continue`, held on both sides by a twin test
  ([#2018](https://github.com/eQuantic/equantic-ui/issues/2018), under
  [#160](https://github.com/eQuantic/equantic-ui/issues/160)). Proposed and archived through OpenSpec
  (`openspec/specs/release-contract`).
