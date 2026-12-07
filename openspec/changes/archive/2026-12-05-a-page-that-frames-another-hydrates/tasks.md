## 1. The harness

- [x] 1.1 Let happy-dom load a frame's page, so that a child frame, which may not navigate, is set at its address with an empty document and nothing is fetched
- [x] 1.2 A page of `tests/HydrationSite` draws two talking frames, one of its own site whose page is counted and one of another site, and hydrates; a page whose frame address the server keeps in a static field is named with both addresses
- [x] 1.3 Prove it: with the harness as it was, both cases fail on `NotSupportedError`; with it, both pass, nothing is fetched and the posts raise nothing

## 2. The server's lowering

- [x] 2.1 `LowerWebFrame` writes the size with the visitor's `Size` and `Rigid`, as the browser's twin does
- [x] 2.2 `WebFrameRealizerTests` pins `flex-shrink: 0` and `calc(100vh - …)`; with the lowering as it was, it and both hydration cases fail on the frame's class

## 3. The docs

- [x] 3.1 The wiki's Testing page says a frame stays empty, in the five languages, on the wiki branch of this pull request
- [x] 3.2 A ledger entry citing #2097, as a file of its own under `docs/ledger/`
- [x] 3.3 The full local suites, then validate with `openspec validate --all --strict` and archive the change
