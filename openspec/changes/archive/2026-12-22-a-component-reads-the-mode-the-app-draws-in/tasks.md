# Tasks

## 1. The context and its readers

- [x] 1.1 `ComponentContext.AppMode`, `BuildOwner`'s readers of it, and the contexts a realizer makes for a subtree carry it. Verify: a test per realizer that a subtree's context answers what the outer one does
- [x] 1.2 The twins transpiled again. Verify: the pins, and the same reader and bystander counts on both engines
- [x] 1.3 The guard over the SDK's libraries. Verify: it fails with a read put into one of them

## 2. The web

- [x] 2.1 The server's one answer, for the page's colors, its components and the cookie's name; `UseInitialThemeMode` over the request. Verify: a renamed cookie, a cookie turned off, `system`, and a function of the request, each read from the served page
- [x] 2.2 The runtime's module and the controller: the choice, null, the system's change. Verify: specs, and the page of the issue in a browser under both color schemes
- [x] 2.3 Hydration builds what the server wrote, then its readers settle. Verify: `HydrationAssert` under a dark system reports no difference, and only the reader builds

## 3. Photon

- [x] 3.1 `SystemSettingsFollower` holds the choice; `PhotonThemeController` hands it over, one applied before the window included. Verify: the spec's scenarios on the engine
- [x] 3.2 Windows, iOS and Android attach it, and a test fails for a shell that builds a host and does not. Verify: #2614 measured before and after, on an iOS simulator and an Android emulator
- [x] 3.3 macOS draws what the controller applies, and follows the system while the app chose nothing, through the follower #1382 gave its window. Verify: the guard over the shells reads it attached, and `MacSettingsWindowTests` turns the appearance under a window that chose, one that handed its choice back and one that follows, twice
- [x] 3.4 The studio's switch reads the context. Verify: the sample opened dark marks Dark

## 4. Proof and documentation

- [x] 4.1 The wrong variant, the mode in the shared list, fails on a theme reader that builds, on both engines
- [x] 4.2 The plan's §2.3, `FLUTTER-PARITY.md`, the ledger entry, and the wiki in five languages with Upgrading; the company site searched
- [x] 4.3 The served runtime's growth recorded, and the full suites, in CI on Linux and Windows and on a Mac
