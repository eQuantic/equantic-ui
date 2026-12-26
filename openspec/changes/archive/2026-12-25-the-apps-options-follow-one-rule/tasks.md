# Tasks

## 1. The rule

- [x] 1.1 `UIOptions`: `ServerRendering`, `HotReload`, `PoweredByHeader` and `LinkedShellStylesheet` are properties, and
  `WithSsr`, `EnableSsr`, `DisablePoweredByHeader`, `WithoutPoweredByHeader` and `UseLinkedShellStylesheet` go
- [x] 1.2 `ConfigureThemeCookie` in place of `UseThemeCookie` and `WithoutThemeCookie`; `AddAssetProvider<T>` in place of
  `WithAssetProvider<T>`; `AllowServerActionTypesFrom` in place of `AllowedDeserializationAssemblies`
- [x] 1.3 `ConfigureContentSecurityPolicy`, for a package, in place of the `ContentSecurity` getter, and what the server reads
  back is internal
- [x] 1.4 `HtmlShellOptions`: `Title` and `HtmlClass` alone, `ConfigureMetadata` in place of `AddDescription`, and the
  addresses of `AddPreconnect`, `AddStylesheet` and `AddScript` as `AssetBuilder` takes them
- [x] 1.5 `GtmOptions` and `ImageOptimizationOptions` are properties alone, and `[Page(ServerRendering = false)]` in place of
  `DisableSsr`
- [x] 1.6 `TheOptionsFollowOneRuleTests` reads the members and fails on one against the rule

## 2. Configuration

- [x] 2.1 `Eq:UI` and `Eq:ThemeCookie`, checked at start
- [x] 2.2 `Eq:Gtm` and `Eq:Gtm:Containers:<id>`, checked at start
- [x] 2.3 `Eq:Images`, a list replacing the default one, the cache under the system's temporary folder
- [x] 2.4 The shell's lambdas run over the app's services

## 3. The server's own work

- [x] 3.1 The plumbing types and `UIExtensions.BuildId` become internal
- [x] 3.2 `TheServersPlumbingIsItsOwnTests` walks the surface from the types an app names

## 4. What an app reads

- [x] 4.1 Samples, template, benchmark, `CLAUDE.md`
- [x] 4.2 The wiki's pages in five languages, and the Upgrading entry in the two it is written in
- [x] 4.3 `PublicAPI`, `developer-surface.baseline.txt` and the ledger
