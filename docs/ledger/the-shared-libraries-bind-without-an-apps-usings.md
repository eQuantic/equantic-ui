- **2026-12-19 · The SDK's shared libraries bind the same in an app with implicit usings off**: a Bug under #2498
  ([#2520](https://github.com/eQuantic/equantic-ui/issues/2520)), found while proving #2519. A web app with
  `ImplicitUsings` off failed its build with EQ2004 in `eQuantic.UI.Spreadsheets`: the SDK hands eqc the shared
  libraries' sources beside the app's own, eqc binds them in the app's compilation with the app's global usings, and
  `Math` and `CultureInfo` did not bind there. 101 files of Components, Charts and Spreadsheets leaned on their own
  project's implicit usings. Each now states its usings, and the three projects and the twelve icon packs, whose
  catalogs also join the compilation, turn implicit usings off, so their own build fails on a file that forgets one.
  `TheSharedLibrariesBindWithoutAnAppsUsingsTests` compiles every such source together with no global using, as eqc
  does: it fails on main's sources and passes, and the app with implicit usings off builds through the SDK. Proposed and
  archived through OpenSpec (`openspec/specs/referenced-projects`).
