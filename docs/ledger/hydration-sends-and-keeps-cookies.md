- **2026-12-05 · A page is hydrated in a test as a browser holding cookies sees it**: a Task under #898
  ([#2102](https://github.com/eQuantic/equantic-ui/issues/2102)). `HydrationAssert` asked for the page with no cookie
  and kept none across a redirect, so a page drawn for a cookie could only be hydrated in its anonymous form: a real
  site's pages, marked for an editor behind a preview link that turns a ticket into two cookies, passed their rows
  vacuously. `HydrationOptions.Cookies` now names the cookies the browser holds; the harness follows each redirect
  itself with a jar that keeps what each answer sets, Path and Max-Age honoured, and gives the window's own jar every
  cookie before the page's scripts run, `HttpOnly` kept, so the page's server actions carry them; a Secure cookie
  reaches them on the loopback, as a browser sends it there, one named `__Host-` or `__Secure-` too. Proved both ways: with the harness as it was, and with
  cookies sent on the page's request alone, the page drawn for a cookie and the one a redirect leads to fail, the
  second saying its server action heard nothing.
