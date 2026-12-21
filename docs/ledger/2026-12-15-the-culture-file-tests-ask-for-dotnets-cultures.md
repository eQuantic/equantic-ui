- **2026-12-15 · The culture file tests ask for .NET's cultures, not the account's.** Two tests of #2292 failed on a
  Windows account in pt-BR: ASP.NET builds a request's culture with the account's overrides by default, and there the
  request's pt-BR took Windows' own data for it, which differs from .NET's (two decimal digits rather than three, no
  AM/PM designators, another long date pattern), so the page wrote its format into the document, as designed for a
  culture changed from .NET's. The file the server serves was .NET's all along. The tests' host now asks for the
  cultures without the overrides, so the suite holds on any machine; whether the SDK should default to that is #2398
  ([#2386](https://github.com/eQuantic/equantic-ui/issues/2386)).
