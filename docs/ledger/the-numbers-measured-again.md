- **2026-12-12 · The runtime, the pages and the AOT row measured again, from one tree**: every step that moved the
  served runtime since 0.2.0-preview.80 built again at its own merge and at the commit before it, each with its own
  bun arguments or its own eqc, and its core (`runtime.js` and its static chunks since #2260) measured raw, `gzip -9`
  and `brotli -q 11`: 1,735,683, 425,369 and 336,697 bytes at .80, 574,475, 179,689 and 155,027 at `b0bda507e`. The
  dashboard sample's pages measured again with `scripts/measure-page-downloads.py` in Release and Production agree
  with #2196's tables on 30 of 32 routes byte for byte raw; `/sheet` and `/table` grew with #2267, which merged after
  the last slice was measured. Blazor's `blazor.web.js` from the SDK `global.json` selects (10.0.9) is 200,538, 54,980
  and 47,537; the 246,229 #2194 recorded was .NET 11.0.0's file. The Native AOT row and the app lifecycle on every
  target are read from CI's run of `main`. Written in `docs/SERVED-RUNTIME-GROWTH.md` with the method, in the wiki's
  Performance, Runtime and Build Flow pages in five languages, and on the site
  ([#2240](https://github.com/eQuantic/equantic-ui/issues/2240)).
