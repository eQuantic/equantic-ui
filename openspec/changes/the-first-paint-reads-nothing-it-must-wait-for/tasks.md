# Tasks

## 1. Measure the cause

- [x] 1.1 Publish the benchmark's eQuantic.UI app before #2295 (`c28ee9a7b`) and after it (`aede865b5`) in Release.
      Serve both in Production behind the benchmark's HTTP/2 proxy, record the cold waterfall and the paint timings of
      `/`, `/grid` and `/form` under the weak 4G, and write the timeline into #2298

## 2. A first visit paints from its document

- [x] 2.1 `ShellResources.StyleFor`: the sheet's text in the head for a browser without it, the file fetched after the
      content with `media="not all"`, and the `eq-shell` cookie set. The link for a browser whose cookie names the sheet.
      Neither cookie nor fetch without the app's consent
- [x] 2.2 The shell's template writes the style element, the link or the fetch, each with the request's nonce
- [x] 2.3 `FirstPaintTests`: every dashboard route on a first visit holds no render-blocking resource and carries the
      sheet; a later page links it and nothing else; a cookie for another sheet; consent not given; the instrument on
      #2283's document. It fails without the change
- [x] 2.4 `DocumentShellTests` read the sheet where a first visit carries it; `DocumentBudgetTests` re-recorded
      (`EQ_UPDATE_DOCUMENT_BUDGET=1`), its diff read

## 3. Proved against the real thing

- [x] 3.1 The waterfall and FCP of `/`, `/grid` and `/form` again, cold, and a later page with the cookie and the cache
- [x] 3.2 The benchmark's quick run (`--frameworks equantic-ui,blazor-server`) for FCP, the first click and the bytes
- [ ] 3.3 Suites: Server, Web (with the wiki branch), Compiler, Conformance (`EQ_REQUIRE_JS=1`), TestRuntime, and every
      project of CI's `rest` group, `eQuantic.UI.Testing.Tests` among them
- [ ] 3.4 e2e `every-route`, `content-security` and `document-preloads` against the dashboard in Production

## 4. Documentation

- [x] 4.1 The wiki's pages on the served document, in all five languages, on the branch named like this one
- [x] 4.2 One ledger entry citing #2298 under `docs/ledger/`
- [ ] 4.3 The change archived with `openspec archive --yes`
