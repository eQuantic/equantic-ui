- **2026-12-19 · What answers an anonymous request leaves compressed**: a page's document and an action's JSON went out
  uncompressed for everyone, since a compressed answer that holds a secret beside text another site chose gives the secret
  away through its length (BREACH). The SDK now decides per request: an answer is compressed when the request carries none
  of what a browser attaches on its own (an `Authorization` header, a client certificate, a signed-in identity, a cookie
  not known to hold no secret), which makes it a request anyone could send and read. The SDK's own cookies and Google
  Analytics' (`UseGtm`) hold no secret, an app declares its own with `ConfigureCompression(c => c.AllowCookies(…))`, and
  `AssetsOnly()` keeps every answer as it is for an app that admits by network address. The decision is a subclass of
  ASP.NET Core's `ResponseCompressionProvider` that replaces ASP.NET's own wherever it was registered, so an app that
  widened the media types itself no longer compresses a signed-in visitor's page. Brotli moved from its quality 1 to 4:
  fed the 4 KB pieces ASP.NET writes, quality 1 left the benchmark's `/` in 21,147 bytes, larger than gzip's 15,759; it
  now leaves in 10,866 from 111,514, and `/grid` in 57,444 from 1,311,582. `AnonymousCompressionTests` holds the rule on
  Kestrel, failing with ASP.NET's own provider and without the change, and `DocumentCompressionTests` holds Brotli under
  gzip on every route of the dashboard. [#2333](https://github.com/eQuantic/equantic-ui/issues/2333)
