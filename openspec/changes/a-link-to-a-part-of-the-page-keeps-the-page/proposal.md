# A link to a part of the page keeps the page

## Why

Closes #3145, a bug of the web runtime under "The transpiler's fences hold on every path, part ten" (#3142).

A link to another part of the page on screen, `Link("#prices", …)` with a `Bookmark = "prices"` further down, builds the page
again: a new instance, its data asked of the server once more, a navigation announced to analytics, and what the reader had
typed, opened or counted is gone. The browser moves to the fragment by itself, and the router leaves the click to it. It then
fires `popstate`, the event it fires for Back, and the router took every `popstate` for a navigation. Back over such a link
takes the same path, and so does `Navigator.Of(context).Go("#prices")`.

## What Changes

- An address whose path and query are the ones of the page on screen moves the scroll and the focus, and keeps the page: no
  new instance, no request and no `eq:navigate`. It holds for a link, for Back and Forward, for the address bar and for
  `Navigator.Go`.
- Back over such a link returns the reader to where they pressed it. The browser pushed that entry, and nothing had been
  written on the one it left.
- An address whose path or query differs is a navigation, as today. One that has not been drawn when the reader goes Back is
  let go: the page that never left stands where it stood, and is not built again.
- The page on screen keeps its own `context.Route`, `Navigator.Location` and title until the next one is drawn. They changed as
  the navigation began, so what the page drew while the next one loaded was the next one's.
- A page that goes to a part of itself as it mounts, as a calendar that opens on today does, is drawn once.

- An address that failed to load, an error in its place, is asked for again by any move to it.

Nothing an app writes changes. The change is in the browser's runtime (`router/router.ts`) and its boot script, which says
when the next page is on screen. No public surface and no developer surface moves, and Photon is not
touched.

An app that counted a page view for a part of a page counts one less: Google Tag Manager's `page_view` follows
`eq:navigate`.

It follows `docs/PRINCIPLES.md`'s rule that a doubt starts with how Flutter solves it, and it bends none.
