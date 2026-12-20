- **2026-12-19 · The person's settings reach every frame, on every Photon shell and on the web**: a person tells
  their system four things an app must honour (light or dark, more contrast, less motion and larger text), and each
  had been wired into Photon shell by shell, most of them not: only iOS read Reduce Motion, once and never followed;
  no shell read the text size, which the engine has grown every role by since its first day; Windows read no
  contrast; and the runtime asked the browser for reduced motion in five private places while a component could not
  ask at all. `SystemSettings` is now one record in the vocabulary, every member `required`, and a host is built with
  it, so a shell that leaves one out does not compile; `PhotonHost.Settings` replaces the host's `Mode`, `Contrast`
  and `ReducedMotion`, and `SystemSettingsFollower` lays over it only what the system changed. Every shell states all
  four at start and follows what its platform announces (macOS follows in #1382). A component reads
  `context.ReducedMotion` where it reads the density, and the web asks the browser once. On Android the generated
  launcher now handles a change of the font scale itself, which fixes a defect: changing the system's font size
  rebuilt the activity, and the app's screen and state with it (measured on an emulator, with and without
  `FontScale` among the declared changes). The testers state the settings too (`PhotonTester`'s `contrast` and
  `reducedMotion`, `ComponentTester`'s `reducedMotion`, `HydrationOptions.ReducedMotion`) and a host built by hand
  changes shape ([#499](https://github.com/eQuantic/equantic-ui/issues/499), slice 2 of
  [#2450](https://github.com/eQuantic/equantic-ui/issues/2450)). Proposed and archived through OpenSpec
  (`openspec/specs/system-settings`).
