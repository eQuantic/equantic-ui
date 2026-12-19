# Tasks

## 1. The decision

- [x] 1.1 `AmbientCredentials`: a request carries a credential when it has an `Authorization` header, a client
      certificate, an identity the app's authentication found, or a cookie not known to hold no secret
- [x] 1.2 `AnonymousAnswerCompression`: ASP.NET's `ResponseCompressionProvider`, with the answers compressed only for an
      anonymous request; `AddUI` puts it in place of ASP.NET's own wherever that was registered
- [x] 1.3 `CompressionBuilder` (`AllowCookies`, `AssetsOnly`), `UIOptions.Compression` and `ConfigureCompression`;
      `CookiePattern` for a name and a family of names; a declaration that covers a credential refused
- [x] 1.4 `UseGtm` declares Google's cookies
- [x] 1.5 `AnonymousCompressionTests` on Kestrel: a page and an action's JSON compressed for an anonymous request, and
      left as they are for one with a cookie that holds the secret the page writes, an `Authorization` header or a
      signed-in identity; the SDK's, GTM's and the app's declared cookies keep a request anonymous; `AssetsOnly`; an app
      that registered compression first or widened its media types; proved failing without the provider and with
      ASP.NET's own

- [x] 1.6 Brotli at `Optimal`: `DocumentCompressionTests` holds every route of the dashboard smaller in Brotli than in
      gzip, failing at `Fastest` on every one

## 2. Measured

- [x] 2.1 The benchmark's `/`, `/grid` and `/form`, published in Release and served in Production on Kestrel, measured
      anonymous in Brotli and gzip and with a cookie

## 3. Documentation

- [x] 3.1 The wiki's Server Integration (a section under 0.3.0-preview.2), Security and Performance pages, in English,
      Portuguese, Spanish, French and German, on the wiki branch named like this pull request's
- [x] 3.2 One ledger entry citing #2333
