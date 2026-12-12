- **2026-12-12 · A page's first paint waits for nothing its document does not carry**: a Bug under #2194
  ([#2298](https://github.com/eQuantic/equantic-ui/issues/2298)). Since #2283 linked the shell's stylesheet, a cold page
  painted about twice as late under the benchmark's weak 4G. The sheet was the page's one render-blocking request, one
  round trip after the document's, and its bytes crossed beside every module the head preloads. A browser that does not
  have the sheet is now sent its text in the head, byte for byte the linked file. The document fetches the file after
  its content with a stylesheet link that matches no medium, and the response sets an `eq-shell` cookie naming it. A
  request whose cookie names the sheet is sent the link, which the cache answers. Under an app's cookie consent policy
  that has not been given, every page carries the sheet. Measured on the benchmark's app, cold, in Chromium under the
  weak 4G: the first paint of `/` at 452 ms before #2283, 760 after it and 428 now, of `/grid` 432, 848 and 428, and of
  `/form` 436, 624 and 436. A later page's document is #2283's to the byte (`/` 97,292), and a first page's carries the
  15,650 bytes of the sheet besides. `FirstPaintTests` fails when a dashboard route's first visit waits for a resource
  its document does not carry. Proposed and archived through OpenSpec (`openspec/specs/served-document`).
