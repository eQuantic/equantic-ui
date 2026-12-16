# Tasks

## 1. The contract and the rule

- [x] 1.1 `IMaps` in the vocabulary: `IsAvailable`, `SearchAsync`, `ShowAsync`
- [x] 1.2 `SystemLinks`, the shell's door to its system, with `UrlLauncher` and `MapLauncher` composed over it, and the
  three dialects, `WindowsMaps`, `AndroidMaps` and `AppleMaps`. Verify:
  - `UrlLauncherTests` hold the launcher's rule over a door that records what reached it;
  - `MapLauncherTests` hold each dialect's links, the order (the app's link first, the web's second), false with
    nothing handed when nothing claims either, `IsAvailable` opening nothing, the caller's mistakes, and coordinates
    in a `pt-BR` culture

## 2. The shells

- [x] 2.1 `WindowsLinks`, `AndroidLinks`, `MacLinks` and `IosLinks` replace the four launchers, and each shell registers
  `IUrlLauncher` and `IMaps` over its own
- [x] 2.2 Windows asks for a command or an app id. Verify: `ASchemeAStoreAppClaims_IsClaimed` answers true for
  `bingmaps` where Maps is installed, and fails when the question asks for the command alone
- [x] 2.3 The Android `queries` fragment lists `geo`. Verify: `PhoneLinkQueriesTests`
- [x] 2.4 On the Android emulator, a search and a labelled point open the map app, and `IsAvailable` answers true:
  Google Maps received `geo:38.7077,-9.1365?q=38.7077,-9.1365(Caf%C3%A9%20%28Baixa%29)`, and the merged manifest lists
  `geo`. A start made while the app was behind Maps was refused by the system and still answered true, which is #2362
- [x] 2.5 On Windows, a search and a labelled point open the Maps app, and `IsAvailable` answers true
- [ ] 2.6 On the iOS simulator and on a Mac, a search and a point open Maps (left on #916)

- [x] 2.7 The server's render and the browser register an unavailable `IMaps`. Verify:
  `APageTakingMaps_RendersOnTheServer_WithNoneToOpen` and `maps.spec.ts`

## 3. Documentation

- [x] 3.1 The wiki's Capabilities page, in its five languages: "A place in the person's map", under the mark of
  0.3.0-preview.2, and the shell table's `IMaps` row
- [x] 3.2 One ledger entry under `docs/ledger/` citing #916
