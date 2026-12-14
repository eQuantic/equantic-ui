## Why

Part of #916, a sub-issue of #774 (device capabilities on the phones). Since #778 a Photon app opens a link through
`IUrlLauncher`, and a map is one of the links, but the link that opens the person's map differs per system:
`https://maps.apple.com/?q=…` opens Maps on an iPhone and only a web page on Android, `geo:0,0?q=…` opens the map app on
Android and nothing on an iPhone, and Windows' Maps app answers `bingmaps:`. A write-once component that shows a shop's
address in the person's map would have to know which system it runs on and which link each one wants, the platform
knowledge the product principle says the SDK derives itself.

This change gives the vocabulary one call for it and realizes it in the four Photon shells. Proved here on Windows and on
the Android emulator. The iOS simulator and the Mac stay on #916.

## What Changes

- **The vocabulary** gains `IMaps`, registered by every Photon shell:
  - `SearchAsync(query)` opens the person's map searching for a text;
  - `ShowAsync(latitude, longitude, label)` opens it on a point;
  - `IsAvailable` answers, without opening anything, whether something on the device opens a place.

  A blank search and coordinates out of range throw: they are the caller's mistake, as a relative URL is for
  `IUrlLauncher`.
- **Each shell composes its system's link.**
  - Windows: `bingmaps:`, which the Maps app claims.
  - Android: `geo:`, which every map app claims.
  - macOS and iOS: `https://maps.apple.com`, which the system hands to Maps.

  Where the system's map app is missing, Windows and Android open the same place on a map's web page (Bing Maps, Google
  Maps). The links do not pass the app's `OpenUrlPolicy`, which judges links an app hands over: the shell composed these
  from typed values, so `Program.cs` declares nothing for them.
- **An Android app may always ask about `geo`.** The build's `queries` element lists `geo` beside `http` and `https`, so
  `IsAvailable` tells the truth.
- **A shell's door to its system is one class.** `SystemLinks` (Hosting) is how a shell hands its system a link and asks
  whether something claims one. `UrlLauncher` becomes a sealed class over it and the app's policy, and `MapLauncher` the
  base of the three map dialects (`WindowsMaps`, `AndroidMaps`, `AppleMaps`) over it. Each shell writes `WindowsLinks`,
  `AndroidLinks`, `MacLinks` or `IosLinks` once.
- **Windows sees an app from the Store.** Asked which command opens a scheme, Windows answered that nothing claimed
  `bingmaps` (Maps) or `mailto` (the new Outlook): a packaged app has an app id and no command. `CanOpen` now asks for
  either, so it answers true for both, where it answered false before.

## Parts and surfaces

- **The vocabulary** (`eQuantic.UI.Primitives`, contract): `IMaps` is added. Nothing is removed.
- **Hosting** (`eQuantic.UI.Native.Hosting`, experimental):
  - added: `SystemLinks`, `MapLauncher`, `WindowsMaps`, `AndroidMaps` and `AppleMaps`;
  - changed: `UrlLauncher`'s constructor takes a `SystemLinks`, and its abstract `Hand` and `Claimed` move to it.
- **The shells** (experimental): `WindowsUrlLauncher` and `MacUrlLauncher` go, replaced by the internal `WindowsLinks` and
  `MacLinks`. The internal `IosUrlLauncher` and `AndroidUrlLauncher` become `IosLinks` and `AndroidLinks`. An app that
  constructed a shell's launcher itself constructs `new UrlLauncher(policy, links, logger)` instead. Nothing in this
  repository did outside the tests.
- **The build** (`eqicon`): the Android `queries` fragment lists `geo`.
- **The server and the runtime**: the server's render registers an absent `IMaps`, and the browser an unavailable
  `WebMaps`, so a page that takes one constructs on the web. The served runtime grows by 33 bytes gzipped.
- **The developer surface** does not move: no MSBuild property, configuration section or template parameter.

## Principles

- Follows 1 (no platform artifact): no scheme is declared, and the Android `queries` element is written by the build.
- Follows 4 (written once, realized per target): one contract, the system's link per shell.
- Follows 5 (no target's word): `IMaps`, `SearchAsync` and `ShowAsync` name a map, not Bing, Apple or Google.
- Follows 9 (the structural fix): one class per shell for its system's door, rather than a second launcher beside the
  first.
- Follows 11 (object orientation): the rule is a base class, and each system's links are a subclass of it.
- Follows 13 (break freely in preview): the two public launcher classes go with no forwarder.
