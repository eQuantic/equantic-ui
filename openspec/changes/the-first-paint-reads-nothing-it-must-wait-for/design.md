# Design

## The measurement

The cold waterfall of the benchmark's `/` (Chromium, 150 ms RTT, 1.6 Mbps down, 750 Kbps up, 4x CPU, behind the
benchmark's HTTP/2 proxy, medians of 7 runs) is on #2298:

| | before #2295 | after #2295 |
|---|---:|---:|
| document's first byte | 301 | 293 |
| shell stylesheet: sent / first byte / done | inline | 301 / 467 / 729 |
| modulepreloads sent | 414 | 317 |
| first contentful paint | 452 | 764 |

A render-blocking request that starts after the document's first byte costs at least one more round trip. A cold page
that links its sheet therefore cannot paint before `first byte + RTT + the sheet's transfer`. Here that is already
later than the inline sheet's paint, before the bandwidth shared with the modules is counted.

## How others decide it

- **Flutter** on the web draws to a canvas and ships no stylesheet. What it does keep is the rule this change applies:
  what the first frame needs is in hand when the frame is drawn, and nothing waits on a fetch it could have been given.
- **Angular**'s server rendering inlines the critical CSS of each page (Beasties) and loads the full sheet without
  blocking. **Astro** inlines a stylesheet below a size threshold and links the rest. **Next.js** links its CSS by
  default, and its `inlineCss` option writes all of it into the head, trading the cache for one fewer round trip.
- The cookie variant, inlining on a first visit and linking once the cache holds the file, is the approach Filament
  Group published for critical CSS. A cookie is the one signal a server receives about a browser's cache, since cache
  digests never shipped.

## Decisions

1. **The whole sheet is the critical part.** The sheet is the theme's custom properties (4,258 of 15,618 bytes), the
   contrast block, the document's rules, the type roles, the elevations and the control classes. The markup a server
   renders names all of them. A subset would be a hand-kept list of what a first paint needs, and a page outside it
   would paint unstyled.
2. **Inline on a first visit, linked after.** Measured on `/`, `/grid` and `/form`, the cold paint comes back to the
   inline sheet's, and a later page's document stays #2283's size. Inlining on every page would cost every later
   document the 15.6 KB that #2283 saved. Linking on every page cannot paint before `first byte + RTT`.
3. **The cookie says which file, not who.** `eq-shell` holds the 16-hex hash of the sheet, `HttpOnly`, `SameSite=Lax`,
   at the app's path base, for the year the file is cached. A request whose cookie names another file (another theme,
   another mode, another release) is a first visit for the sheet it paints from now.
4. **The fetch is a stylesheet that matches no medium.** `<link rel="stylesheet" media="not all">` after the content
   applies to nothing and blocks nothing. It is the same request the later link makes, so the cache answers that link.
   Measured: Chromium fetches it at `VeryLow` priority once the document is read (at 1,629 ms on `/`, behind every
   module), and Firefox fetches it and lists it in `document.styleSheets` with the medium `not all`. WebKit was not
   measured here. `rel="prefetch"` would be the plain word, and Safari does not implement it. A cookie set without the
   fetch would claim a file the browser never received.
5. **Consent is the app's.** Under a cookie policy that has not been given consent (`ITrackingConsentFeature.CanTrack`
   false), no cookie and no fetch are written. Every page carries the sheet, which is correct and as fast to paint.
6. **Rejected, with numbers.** A preload of the sheet, or a `Link: rel=preload` header, starts the request no earlier
   than the head already does (8 ms after the first byte), and does not stop the modules sharing its bandwidth. An
   early hint (HTTP 103) would start it during the server's render. Kestrel cannot send an informational response
   other than `100 Continue` (no API in ASP.NET Core 10). Lowering the modules' priority delays the first click, and
   still leaves the sheet's own round trip after the document's.
