# Design

## Prior art

- **Flutter** has no map call of its own (`docs/FLUTTER-PARITY.md`, the row for platform channels).
  - An app opens a map through `url_launcher` with a link it composes per platform, or through a community package
    (`maps_launcher`, `map_launcher`) that composes it.
  - The cost is the platform knowledge this issue is about: the developer learns which link each system answers, and
    on Android declares `geo` in the manifest's `queries` for `canLaunchUrl` to see it.
- **.NET MAUI** has one: `Map.Default.OpenAsync(location or placemark, MapLaunchOptions)`, and `TryOpenAsync`, which
  answers false where it fails (`Microsoft.Maui.ApplicationModel.Map`).
  - Each platform composes its link: `bingmaps:` on Windows, a `geo:` intent on Android, `maps.apple.com` on iOS and
    macOS.
  - Its options add a name and a navigation mode (directions).
  - It is a static entry point over a default instance, and it has no fallback when the map app is missing.
- **Blazor** has none: a page links to a map's web page with an anchor, or calls JavaScript.

What this design keeps from MAUI is the shape: the shell composes its system's link from a place.

What it does differently:

- **A contract the app takes**, as every other device capability is (`IMaps`, resolved from the container, with
  `IsAvailable`), rather than a static entry point.
- **A fallback to a map's web page** where the map app is missing: Windows without Maps, which Microsoft no longer ships
  on every edition, and Android with no map app.
- **One base class for the rule**, so the shells cannot disagree about a caller's mistake or about the order in which
  links are tried.

Directions (MAUI's navigation mode) are left out: no issue asks for them yet.

## Decisions

1. **A contract of its own, not a link for `IUrlLauncher`.** A place is not a URL the app writes. If the app wrote the
   link, it would have to know each system's dialect. If the SDK widened the app's `OpenUrlPolicy` by `geo` and
   `bingmaps`, any link that arrived in content with those schemes would pass `OpenUrlAsync` too. The map's links are
   composed from typed values, so they need no policy, and the app's policy keeps judging only what the app hands over.
2. **One door per shell, shared by both contracts.** The shells' launchers were subclasses of `UrlLauncher`, each
   holding its system's two calls. A map realization needs the same two calls without the app's policy. So the calls
   move to `SystemLinks`, which each shell writes once, and both `UrlLauncher` (with the policy) and `MapLauncher`
   (without it) are composed over it. The alternative, an internal door on `UrlLauncher` that skips the policy, would
   tie the map to an `IUrlLauncher` an app can replace, and would register the shell's concrete launcher in the
   container, where the wiki's shell table reads every registration as a contract.
3. **The dialects live in Hosting.** `WindowsMaps`, `AndroidMaps` and `AppleMaps` compose URLs and call nothing
   platform-specific. In Hosting, the suite proves all three on any system, Android's included, which no test project
   here can load. The shells register the one that fits with their own `SystemLinks`.
4. **The app's link first, the web's second, asked in the query form.** `MapLauncher` hands over the first link
   something claims. A missing map app costs no dialog, and a device with neither answers false. `IsAvailable` is the
   same question about a search's links.
5. **Coordinates are written in plain decimals with the invariant culture.** A Portuguese culture writes `38,7077`,
   which every map reads as two numbers, and the round-trip format writes a point within metres of the equator as
   `5E-05`, which no map link reads (found by the review).
6. **Windows asks for a command or an app id.** A program installed the classic way has a command for its protocol. An
   app from the Store has an app id and no command, and Maps is one. Asking for the command alone, as `CanOpen` did,
   answered false for `bingmaps` and `mailto` on a machine where both open (measured with `AssocQueryString` on Windows
   11: `ASSOCSTR_COMMAND` failed with `0x80070483`, `ASSOCSTR_APPID` named `Microsoft.WindowsMaps_8wekyb3d8bbwe!App`).
7. **Android always lists `geo` in `queries`.** Every app may open a place, and a query of `geo` reveals only which apps
   open maps. Listing it for every app costs a line of the merged manifest. Detecting whether this app's code calls
   `IMaps` would cost a generator, for nothing the line costs.
