# Design

## Prior art

- **Flutter** has no server. `flutter build web` writes static files, and whatever host serves them compresses them,
  so nothing Flutter sends answers one visitor. Its answer is the one this SDK already gives what every visitor
  receives alike: compressed, always. It has nothing to say about an answer that holds a visitor's data, because it
  never writes one.
- **ASP.NET Core and Blazor.** Response compression decides by media type alone (`ResponseCompressionProvider`), and
  leaves HTTPS off by default (`EnableForHttps`), with documentation that warns of CRIME and BREACH and leaves the
  decision to the app. A prerendered Blazor document is compressed only if the app adds the middleware and turns HTTPS
  on, for every visitor alike. Blazor's interactive server turned on compression for its circuit's WebSocket in .NET 8
  and answered the same class of attack differently: it writes `frame-ancestors 'self'` by default, so another site
  cannot frame the app to drive it, and lets the app turn the compression off. What that costs: the app must know the
  attack to decide, and a site that wants its pages compressed for a crawler compresses them for its signed-in
  visitors too, which is what the documentation site of this SDK did.
- **.NET MAUI** has no server, and nothing to compress.
- **Elsewhere.** Django's `GZipMiddleware` adds up to 100 random bytes to every gzip header since 4.2 ("Heal the
  Breach"): it raises the number of requests an attacker needs, and leaves the oracle in place. Rails masks its CSRF
  token with a fresh pad on every response: it protects that one token, and none of the page's own data.

What this design does differently: it decides per request, from what the request carries, and compresses an answer
only when the answer cannot hold a secret of the visitor's. No app code, and nothing to know about the attack.

## Decisions

1. **The request decides, not the answer.** The SDK writes the document, but it cannot tell which of the page's text
   came from the request: a page reads a route value, a query, a field, and writes it where it likes. What it can tell
   is whether the answer can hold the visitor's secret at all, which needs the request to carry what makes the answer
   the visitor's.
2. **What a browser attaches on its own is a short, known list.** Another site's page can make the visitor's browser
   send the app any request it chooses (a navigation, an image, a form, a `fetch` with `no-cors`), and the browser adds
   the site's cookies (as their `SameSite` allows), the credentials of HTTP authentication (Basic, Digest, Negotiate,
   in `Authorization`) and a client certificate. Nothing else of the visitor's reaches the request: a header of the
   app's own code needs the app's own page to set it. So a request that carries none of the three is one the other site
   could send from its own machine, and the answer is what it would read there. The check also reads the identity the
   app's authentication found, so a credential read from anything else (a scheme of the app's own) counts as well.
3. **A cookie nobody named is a credential.** Nothing in a request says what a cookie holds, so the SDK reads every
   cookie as one, except those known to hold no secret: its own preferences (theme, density, consent, the shell's
   stylesheet, the culture), ASP.NET Core's consent cookie by its configured name, and what an integration declares
   where it writes the cookie (`UseGtm`: `_ga`, `_ga_*`, `_gid`, `_gat*`, `_dc_gtm_*`, `_gcl_*`). The app names its
   own with `AllowCookies`, and a name that could cover a credential is refused at startup: every `.AspNetCore.` cookie
   but the culture's (authentication and its chunks, session, antiforgery, Identity, the external sign-in's), the
   visitor's uploads, and `*` alone. A visitor who carries a cookie nobody named gets the answers as before, which is
   the failure that costs bytes and never a secret.
4. **The scheme does not decide.** ASP.NET reads `Request.IsHttps` for `EnableForHttps`, and behind a proxy that ends
   TLS, the documentation site's case, the request reads `http` while the visitor's connection is HTTPS. The decision
   reads the request's credentials only, the same behind a proxy or not.
5. **Rejected: a signed-in visitor's answer compressed when the browser says the request came from the app's own page**
   (`Sec-Fetch-Site: same-origin` or `none`). A page's own request can carry text another site chose: a site that
   opened a window can navigate it to `/search?q=<guess>` as often as it likes, and the app's page then calls its own
   action with the guess, from its own origin, with the visitor's cookies. The request's origin does not make its text
   the visitor's. **Rejected: random padding**, Django's, which only raises the cost. **Not available: masking**, Rails',
   since the secrets a page holds are the app's data, which the SDK cannot mask.
6. **ASP.NET's own mechanism, in ASP.NET's own place.** `AnonymousAnswerCompression` derives from
   `ResponseCompressionProvider` and overrides `ShouldCompressResponse`: ASP.NET's decision first (the media type, a
   `Content-Range`, an encoding already set), then ours for any type that is not an asset every visitor receives alike.
   `AddUI` removes ASP.NET's own provider wherever it was registered (an app that called `AddResponseCompression`
   before it) and registers this one, and `AddResponseCompression` after it adds nothing, so the rule holds however
   the app touched compression. A provider of the app's own, or ASP.NET's registered by a factory, is not replaced, so
   the options' media types list the assets alone and the answers are admitted by this provider: any other decides by
   the list, and compresses no answer.
7. **The media types are ASP.NET's own.** The answers are the text types ASP.NET compresses by default (`text/html`,
   `application/json`, `text/json`, `application/xml`, `text/xml`, `text/plain`); the assets are the ones the SDK
   compressed before (`application/javascript`, `text/javascript`, `text/css`, `image/svg+xml`, `application/wasm`). A
   type the app adds to the options is an answer, so it is compressed only for an anonymous request. A family as broad
   as `*` (fewer than three characters before its `*`, or no more than `__Host-` or `__Secure-`) cannot be declared,
   since it covers other stacks' session cookies (`_app_session`, `__Host-session`).
8. **An app that admits by address says so.** An intranet that serves whoever reaches it from its network answers by
   something no request header shows, so a request with no credential still gets the network's own answer.
   `AssetsOnly()` compresses no answer there. It is the one case the SDK cannot see, and the only switch.
9. **No `Vary` on the cookie.** The middleware writes `Vary: Accept-Encoding`, and an answer's `Content-Encoding`
   always describes its own body, so a cache that stores either variant hands back a body its client can read. A page's
   answer is never stored in any case (`Cache-Control: no-store`).

10. **Brotli at quality 4.** The SDK set both providers to `Fastest` (#1002). ASP.NET's response compression receives a
   page from `Response.WriteAsync` through a pipe, in pieces of about 4 KB, and Brotli's quality 1 is a one-pass
   compressor that finds little across pieces: the benchmark's `/` left in 21,147 bytes (12,728 compressed whole), and
   `/grid` in 209,987 (67,359 whole), both larger than gzip's fastest (15,759 and 99,606), which the pieces do not hurt.
   Quality 4, .NET's `Optimal`, keeps its window across pieces: 10,864 and 57,444, and on `/grid` in 2.5 ms against
   4.8 ms for quality 1 in pieces. Gzip stays at its fastest, as the encoding of a browser that takes no Brotli.

## What is left

- A signed-in visitor's answers still cross as they are. Compressing them needs the secrets apart from the text a
  request can choose, which is the app's data, not the SDK's.
