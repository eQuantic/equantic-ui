- **2026-11-30 · The hydration e2e reads the arm the window holds**: two cases of `tests/e2e/tests/ssr-hydration.spec.ts`
  failed on main since #1794, which holds the one arm of an adaptive node the window resolves once a page has
  hydrated, with its gate kept as the arm's box: they compared the hydrated page with the server's markup of every
  arm. They now read the server's markup through that rule first, and fail on the commit before #1794, where the
  browser kept every arm. The suite does not run in CI ([#2034](https://github.com/eQuantic/equantic-ui/issues/2034),
  under [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
