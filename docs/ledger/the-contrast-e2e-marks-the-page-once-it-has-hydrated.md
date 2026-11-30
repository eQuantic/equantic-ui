- **2026-11-30 · The contrast e2e marks the page once it has hydrated**: `tests/e2e/tests/contrast.spec.ts` marked
  the muted elements once `load` fired, and on a loaded machine the page hydrated after the marking. Hydration writes
  each served element's attributes as the client's tree says them (#1302), so the marks went with them and the case
  read back no colour at all: one case failed in each of two runs of the whole suite. The cases now wait for the
  page's hydration record and the frames after it. With hydration held until the marking, main's spec fails and this
  one passes ([#2037](https://github.com/eQuantic/equantic-ui/issues/2037), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
