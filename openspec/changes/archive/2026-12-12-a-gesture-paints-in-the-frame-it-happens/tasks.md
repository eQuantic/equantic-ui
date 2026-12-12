# Tasks

Closes #2284. One pull request.

## 1. The cause, measured

- [x] 1.1 The six gestures run with the harness's own script and its own Chromium (Playwright 1.65.2) against the
      benchmark's eQuantic.UI app built from this tree, with every first mutation tagged by what ran it: every
      gesture's first mutation but the route change's ran inside an animation frame callback; the evidence posted on
      #2284
- [x] 1.2 Check against the real thing: the same gestures through `./benchmarks/run.sh --quick --frameworks equantic-ui`,
      unthrottled and on the weak 4G, before the fix

## 2. A gesture's render in its own task

- [x] 2.1 `render-in-the-gesture.spec.ts`: a press's state change, a page's and a nested component's, is in the DOM at
      the end of the press's task with no frame; it fails on main and passes with the fix
- [x] 2.2 The scheduler renders at the end of the asking task, a render asked for during a render waits for the frame,
      and a task's ninth render waits for the frame; each guard proved both ways (without the first, the build's
      request is written in the task; without the second, the loop spec never ends)
- [x] 2.3 The hidden-tab specs moved to the frame path they exist for: a render asked for during a render
- [x] 2.4 Check against the real thing: the probe and the harness again, after the fix

## 3. The cost beyond the frame

- [x] 3.1 The sort, the inline edit and the route change profiled through the DevTools protocol, symbolized with the
      runtime's source maps
- [x] 3.2 The style atomizer looks a declaration up per theme; a spec atomizes the same declarations under two themes
      in both orders, and fails with a memo blind to the theme
- [x] 3.3 What is out of reach (a gesture lowers the whole page) filed under #2194 with its measurement

## 4. Documentation and proof

- [x] 4.1 The wiki's Runtime and CodeEditor pages, in all five languages, on the wiki branch of this pull request
- [x] 4.2 One ledger entry citing #2284, under `docs/ledger/`
- [x] 4.3 TestRuntime, Conformance (`EQ_REQUIRE_JS=1`), Web, Server and Compiler; the e2e specs `every-route` and
      `hot-reload-code`
