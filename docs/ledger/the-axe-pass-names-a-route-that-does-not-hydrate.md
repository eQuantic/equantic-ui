- **2026-12-22 · The axe pass names a route that does not come up.** The pass over the dashboard sample visits every route in
  one case of ten minutes, and waited for each page to hydrate with no limit of its own. A route the runtime never ran on
  held the case for the ten minutes, the failure named neither the route nor what it waited for, and the routes after it went
  unread. One whose module did not load was worse: the runtime says so at once and leaves the server's markup on screen, which
  axe read as if the page had come up. A page now has 15 seconds to load and 15 to hydrate, one that says it did not load is
  not read, and the pass goes on to the next route and fails at its end naming each one it could not read. `every-route.spec.ts`
  takes the same waits, and both cases take their limit from the number of routes, so a runtime broken for every page still names
  them. The waits are written once in `tests/e2e/support/pages.ts`, and a permanent case takes the runtime from one route and the
  page's module from another ([#2495](https://github.com/eQuantic/equantic-ui/issues/2495)).
