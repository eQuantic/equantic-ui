- **2026-12-22 · The axe pass names a route that does not hydrate.** The pass over the dashboard sample visits every route in
  one case of ten minutes, and waited for each page to hydrate with no limit of its own. A route whose module throws or
  whose bundle is missing held the case for the ten minutes, the failure named neither the route nor what it waited for,
  and the routes after it went unread. A page now has 15 seconds to load and 15 to hydrate, and the pass goes on to the next
  route and fails at its end naming each one it could not read. The five other cases that wait for a page to hydrate take
  the same wait, written once in `tests/e2e/support/pages.ts`, and a permanent case takes the runtime away from one route
  and holds the pass to naming it ([#2495](https://github.com/eQuantic/equantic-ui/issues/2495)).
