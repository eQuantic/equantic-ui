# Tasks

## 1. The cause

- [x] 1.1 `/layout`'s four differences read one by one: all are the ring's `<svg>` (classes, `viewBox`, two paths), and
      the text built from the animated value matches
- [x] 1.2 The transpiled `SweepRing` hands `UI$canvas` the numbers 96, and the `Canvas` twin held them as they were

## 2. The fix

- [x] 2.1 The `Canvas` twin normalizes a number through `SizeValue.from` before it turns a hug into a fill
- [x] 2.2 And the sizes an initializer hands it in its config, after the config is assigned

## 3. Held

- [x] 3.1 `canvas-surface.spec.ts`: a canvas built with numbers holds a fixed size, lowers with the server's `viewBox`
      and draws at once; it fails with main's twin and with the lowering-only fix. A canvas whose initializer names
      its sizes in numbers holds them fixed, which fails with the constructor's fix alone
- [x] 3.2 `every-route.spec.ts` passes in Chromium on every route, `/layout` included, where main has four differences
