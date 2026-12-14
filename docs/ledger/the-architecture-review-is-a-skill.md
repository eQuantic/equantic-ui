- **2026-12-14 · The architecture review is a project skill**: a Task under #2353
  ([#2355](https://github.com/eQuantic/equantic-ui/issues/2355)). Before 1.0 is tagged, the SDK's developer surface is
  reviewed end to end in one pass, once every delivery that shapes a contract is on `main` (#2354). The review covers
  which types are sealed or open, the interfaces, dependency registration, the fluent configuration in `Program.cs`,
  naming, contracts, patterns and layering, and reads Flutter's code first, then Blazor's and MAUI's. The procedure is
  `.claude/skills/architecture-review/SKILL.md`, so the same review runs again before each major instead of being
  rebuilt from memory. `scripts/surface-inventory.cs` reads what the signatures do not say from the built contract
  assemblies: the classes an app may derive from that declare nothing to override, the extension points, the interfaces
  and their implementations, and the state an app may change after construction.
