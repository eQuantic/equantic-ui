- **2026-12-27 · A link to a part of the page keeps the page**: a Bug under #3142
  ([#3145](https://github.com/eQuantic/equantic-ui/issues/3145)). The browser moves to a fragment by itself and fires
  `popstate`, the event Back fires, and the router took every `popstate` for a navigation: following `Link("#prices", …)`
  asked the server for the page and built it again, and what the reader had typed or opened was gone. The router holds the
  address of the page on screen now, which the browser's own address does not answer, and an address of that page moves the
  scroll and nothing else, over the link, Back, Forward and `Navigator.Go`. Back returns the reader to where they pressed
  the link, a page left before it was drawn is let go, and one that goes to a part of itself as it mounts is drawn once.
