# Proposal

Closes #2333, a Task under #2328 (a page reaches its first working click with fewer bytes and sooner than Blazor
Server's), in the epic #2327.

## Why

`AddUI` compresses what every visitor receives alike (scripts, styles, SVG, wasm) and leaves every answer to one
visitor as it is: a page's HTML, an action's JSON. A compressed answer that holds a secret beside text another site
chose gives the secret away through its length (BREACH), and the SDK did not tell the answers that can hold one from
those that cannot, so it compressed none. The benchmark's `/` crossed as 108.6 KB where Brotli makes it a fraction of
that, and an SEO crawler flagged 873 pages of the documentation site as served uncompressed. The site then reached
under the SDK and widened ASP.NET's media types after `AddUI`, which compressed every page and every JSON answer for
every visitor, the signed-in ones included: the attack the default was there to prevent.

The SDK can tell them apart, from the request rather than the answer. BREACH needs the visitor's browser to send the
app a request another site chose, carrying what makes the answer the visitor's. What a browser attaches on its own is
known and short: the site's cookies, HTTP authentication and a client certificate. A request that carries none of them
is one the other site could send from its own machine, and read the answer of, so that answer's length reveals
nothing.

## What Changes

- An answer (a page's HTML, a JSON answer, XML, plain text) leaves compressed, in the encoding the browser accepts,
  when its request carries no credential: no `Authorization` header, no client certificate, no identity the app's
  authentication found, and no cookie but those known to hold no secret. An answer to any other request goes out as
  before. What every visitor receives alike is compressed as before, whatever the request carries.
- The cookies known to hold no secret are the SDK's own (the theme, the density, the consent, the shell's stylesheet,
  the culture `CultureSwitcher` writes, and ASP.NET Core's consent cookie by the name the app configured) and the ones
  an integration declares: `UseGtm` declares Google Analytics' and the conversion linker's.
- `UIOptions.ConfigureCompression(compression => …)` states what the SDK cannot know:
  `AllowCookies("ab-variant", "_hj*")` declares cookies that hold no secret, and refuses a name that covers a cookie
  ASP.NET Core or the SDK keeps a credential in, and a family as broad as `*` (`_*`, `__Host-*`); `AssetsOnly()` compresses no answer, for an app that
  admits by the visitor's network address, which no request header shows. `UIOptions.Compression` is the same builder,
  for an integration.
- The decision is a subclass of ASP.NET Core's `ResponseCompressionProvider`, which takes the place of ASP.NET's own
  wherever it was registered, so an app that registers compression itself, or widens its media types after `AddUI`,
  still never compresses a visitor's answer. The options list the assets alone, so a provider of the app's own, which
  `AddUI` leaves in place, compresses no answer either.

- Brotli is written at its quality 4 (`CompressionLevel.Optimal`) instead of 1 (`Fastest`). ASP.NET writes a response to
  its compression in pieces of about 4 KB, and quality 1 compresses each piece nearly afresh: measured on the benchmark,
  `/` left in 21,147 bytes of Brotli against 15,759 of gzip, so the browsers, which all take Brotli first, were sent the
  larger. At quality 4 it leaves in 10,866, from 111,514.

For a developer: nothing to write. A page a crawler or a visitor who is not signed in asks for leaves compressed. A site
that widened `ResponseCompressionOptions.MimeTypes` to have its pages compressed removes that line.

## Parts reached

- The server, `eQuantic.UI.Server`: `AnonymousAnswerCompression`, `AmbientCredentials`, `CookiePattern`,
  `CompressionBuilder`, `UIOptions` and `AddUI`. The public surface grows by `CompressionBuilder` (`AllowCookies`,
  `AssetsOnly`), `UIOptions.Compression` and `UIOptions.ConfigureCompression`. Nothing goes.
- The GTM integration, `eQuantic.UI.Gtm`: `UseGtm` declares Google's cookies.
- eqc, the runtime, the web realizer, the Photon shells, the SDKs and the templates are not reached. The developer
  surface outside C# does not move: no setting, no property, no template parameter.

## Principles

- **1. A developer never writes a platform artifact**: no media type, no header, no provider; the default is right with
  no line, and the two statements left are in the app's own terms (a cookie that holds no secret, an app that admits by
  address).
- **9. The structural fix, the mechanism .NET already has**: the decision is ASP.NET Core's own extension point,
  `ResponseCompressionProvider.ShouldCompressResponse`, and a declaration that could reach a credential fails at
  startup rather than warning.
- **10. Discover, never hardcode**: the bend. Which cookies hold no secret cannot be discovered from a request, so the
  SDK names its own and its integrations name theirs, each where the cookie is written, and every cookie nobody named
  reads as a credential.
