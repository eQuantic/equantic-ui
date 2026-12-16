- **2026-12-15 · A canvas sized in numbers holds its size in the browser.** `/layout` hydrated with four differences
  from the server's markup once #2358 put `SweepRing` on it, and the value that animates caused none of them: all four
  were the ring's `<svg>`. C#'s `Canvas(draw, width: 96, height: 96)` crosses with its float to `SizeValue` conversion
  passed through, and the runtime's `Canvas` twin, alone among the node twins, held the number rather than normalizing
  it through `SizeValue.from`, so the browser built a canvas of 96 as one that fills, with no `viewBox` and nothing
  drawn, where the server had drawn the picture. The twin now normalizes it, from its constructor and from its
  initializer alike, and `every-route.spec.ts` passes on every route ([#2407](https://github.com/eQuantic/equantic-ui/issues/2407)).
