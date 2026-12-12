- **2026-12-12 · A page's first paint waits for nothing its document does not carry**: a Bug under #2194
  ([#2298](https://github.com/eQuantic/equantic-ui/issues/2298)). Since #2283 linked the shell's stylesheet, a cold page
  painted about twice as late under the benchmark's weak 4G. The sheet was the page's one render-blocking request, one
  round trip after the document's, and its bytes crossed beside every module the head preloads. Every document carries
  the sheet again by default, with no cookie and nothing that varies by one; every other saving of #2283 stays. An app
  can choose `UseLinkedShellStylesheet()`: the first page a browser opens carries the sheet and fetches its file without
  waiting for it, an `eq-shell` cookie names the file, and every later page links it from the cache. That saves the
  sheet's bytes on later pages, at the cost of a functional cookie and a document that varies by it. Measured on the
  benchmark's app, cold, in Chromium under the weak 4G, the first paint of `/` came at 452 ms before #2283, 760 after it
  and 424 now; `/grid` at 432, 848 and 420; and `/form` at 436, 624 and 424. A document carries 15,565 bytes of sheet
  (`/` 112,857), which a later page under the option does not (`/` 97,292). `FirstPaintTests` fails when a page's first
  paint waits for a resource its document does not carry, in both modes. Proposed and archived through OpenSpec
  (`openspec/specs/served-document`).
