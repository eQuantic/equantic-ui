## Why

Closes #2102, under #898. A real site's pages are drawn for a cookie: an editor's preview link,
`/preview?token=…&marks=1&to=/about`, turns a ticket into two cookies and redirects to the page, which then draws a
mark around every editable text. Its page tests hydrated every page through `HydrationAssert`, and the marked form of
each passed vacuously: the harness fetched the page with bun's `fetch`, which follows redirects but sends no cookie and
keeps none, and `HydrationOptions` had only `Timeout` and `Width`. Proved by making the marked path throw: the rows
stayed green. The same wall stands in front of any page drawn for a session.

## What Changes

- **`HydrationOptions.Cookies`**, the cookies the browser holds for the page's origin before it asks for the page, by
  name. A name that is not a token, or a value with a character outside a cookie's octets, is refused with an
  `ArgumentException` before anything is served.
- **The harness keeps a jar.** It asks for the page with the cookies, follows each redirect itself, sending the
  cookies held for the address and keeping each cookie its answer sets (Path, Expires and Max-Age honoured, a Domain
  attribute ignored: every cookie is the host's own, Secure sent to https and to the loopback alone), and asks for the
  page's modules with them too.
- **The window holds them.** Before the page's scripts run, every cookie of the page's origin is written into the
  window's own jar as its Set-Cookie said it, `HttpOnly` kept: the page's requests through the DOM's `fetch`, its
  server actions, carry them, and `document.cookie` reads only what a browser lets a script read. happy-dom sends a
  Secure cookie to `localhost` but not to `127.0.0.1`, where the test serves the app, so a Secure cookie is written
  without the attribute on a loopback page.
- **Tests.** A page of `tests/HydrationSite` reads a cookie in its prefetch and checks, once mounted, that its server
  action hears the same word; it hydrates with the cookie given, and through a redirect that sets it `HttpOnly`, and
  fails without it. A cookie no browser could hold is refused.

Nothing changes for a page asked for with no cookie, whose redirects set none.

## Capabilities

### Modified Capabilities

- `component-testing`: a served page is hydrated as a browser holding cookies sees it.

## Impact

- `src/eQuantic.UI.Testing/HydrationOptions.cs`, `HydrationAssert.cs` and `Hydration/harness.ts`: the public surface
  gains `HydrationOptions.Cookies` (`PublicAPI.Unshipped.txt`). No app code changes.
- `tests/HydrationSite` gains `CookiePage` and the `/cookie/set` redirect, `HydrationAssertTests` four cases.
- The wiki's Testing page, in its five languages, and a ledger entry.
- Principles: an instrument that fails beats one that warns. A page drawn for a cookie now fails its row without it,
  instead of passing on the anonymous form.
