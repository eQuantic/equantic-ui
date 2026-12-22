## 1. The option and the harness

- [x] 1.1 `HydrationOptions.Cookies`, refused when a name is not a token or a value holds a character outside a cookie's octets, and passed to the harness as one JSON argument
- [x] 1.2 The harness asks for the page with the cookies, follows each redirect itself keeping what each answer sets, sends them with the page's modules, and writes them into the window's jar, `HttpOnly` kept, before the page's scripts run

## 2. The tests

- [x] 2.1 `tests/HydrationSite`'s `CookiePage` reads a cookie in its prefetch and checks once mounted that its server action hears the same word; `/cookie/set` sets it `HttpOnly` and redirects
- [x] 2.2 `HydrationAssertTests`: the page hydrates with the cookie given and through the redirect, fails without it, and a cookie no browser could hold is refused
- [x] 2.3 Prove it: with the harness as it was, both positive cases fail; with the cookies sent on the page's request alone, both fail, the redirect's saying its server action heard nothing
- [x] 2.4 A Secure cookie a redirect sets reaches the page and its server action on `127.0.0.1`; with Secure written into the window's jar it fails, its server action hearing nothing

## 3. The docs

- [x] 3.1 The wiki's Testing page says the browser can hold cookies, in the five languages, on the wiki branch of this pull request
- [x] 3.2 A ledger entry citing #2102, as a file of its own under `docs/ledger/`
- [x] 3.3 The full local suites, then validate with `openspec validate --all --strict` and archive the change
