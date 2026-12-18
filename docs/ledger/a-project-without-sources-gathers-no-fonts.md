- **2026-12-18 · A project with no source file builds through the Google Fonts target**: a Bug under #2498
  ([#2519](https://github.com/eQuantic/equantic-ui/issues/2519)). A project of either SDK with no `Compile` item stopped
  on MSB4184, `ReadAllText('')`, in `EQuanticGoogleFonts`: the files that mention `GoogleFont` were found with an item
  condition batched over the candidates, and a condition batched over an empty list still runs once, with empty
  metadata. Both SDKs now read the candidates in an item group conditioned on there being one, so a project with none
  reads nothing, and starts no fetch unless a lock beside it waits to be brought in step.
  `AProjectWithoutSourcesGathersNoFontsTests` runs each SDK's shipped target in a real MSBuild: the empty project fails
  with MSB4184 on main's targets and builds with the fix, a project whose sources name a family still hands the fetch
  that file only, and a project with no source and a lock still starts the fetch, which a guard on the whole target
  would skip. The real web SDK, run up to `AssignTargetPaths` over a project with no `Compile` item, shows the same.
  Proposed and archived through OpenSpec (`openspec/specs/font-faces`).
