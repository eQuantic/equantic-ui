- **2026-12-19 · A theme carries typed records of its own**: a design language or an app declares a record of data
  and answers it from `IAppTheme.Values` (`ThemeValues.Of`), a component reads it with `context.Theme.Value<T>()`
  on the server, in the browser and on Photon, and a subtree lays a record over it with `With(values:)`. The values
  cross to the browser with the theme, in the wire a Server Action's result uses, and a record that cannot cross is
  a build error on both SDKs (EQ3108, EQ2020). `eQuantic.UI.Material` publishes the roles it derives as
  `MaterialColorRoles` and carries its sources, as the formula package does, so a page that reads a role gets its
  twin and an app that reads none pays nothing; its light on-container roles moved from tone 10 to tone 30, as
  Google's current scheme states them. Two defects were closed on the way. `EqJson` wrote every `ColorToken` with
  both More legs, equal to its Standard ones when the token states none, and the browser read a More leg's presence
  as a token that switches at More: a token a Server Action returned hydrated to a class the server never wrote.
  And a method group over a call a strategy lowers by its type argument (`Func<Inks> read = context.Theme.Value<Inks>`,
  and `context.Find<T>` on `main`) was written as the method bound to its receiver and lost the type argument, with
  no diagnostic; the group is now the arrow its call is
  ([#2464](https://github.com/eQuantic/equantic-ui/issues/2464), a Task under
  [#1040](https://github.com/eQuantic/equantic-ui/issues/1040)). Proposed and archived through OpenSpec
  (`openspec/specs/theme-values`).
