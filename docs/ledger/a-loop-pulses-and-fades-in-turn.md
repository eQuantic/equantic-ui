- **2026-12-21 · A loop scales, fades and runs in turn, on the web and on Photon**: a block of the 1.0 catalog under
  #193 ([#713](https://github.com/eQuantic/equantic-ui/issues/713)). `LoopEffect` gains `Scale` and `Fade` beside
  `SlideX`, and `LoopMotion` takes `from` and `to` in the effect's unit, a `curve`, a `repeat` (`Restart` or
  `Reverse`, `None` refused) and a `phase` that puts siblings in turn, all constructor arguments with the factory
  mirroring them, so `fromX`, `toX` and the `HideAtRest` initializer go. Two effects compose by nesting: a pulse ring is
  a `Scale` loop inside a `Fade` loop. Photon reads the loop's value from #1559's `CurveSimulation`, which replaced its
  own linear offset, and applies it as a translate, a scale about the centre or a group-opacity layer. The scale is
  a transform of the paint (`DisplayListBuilder.PushPaintTransform`): a box lands on whole device pixels (#1344) before it
  and not after it, as Chrome was measured to do, where a pulsing dot grew in jumps, oval and off its centre. The web keeps the
  browser's clock: the generated stylesheet gains `eq-scale` and `eq-fade`, and the shorthand carries the curve as
  `cubic-bezier()`, the phase as a negative delay and `Reverse` as `alternate`. The web's wrapper takes its child's
  bounds, read off what the child lowered to: it spanned the column, so a dot in one would have pulsed about the column's
  centre. `OpacityMask` shares the helper, so a text it wraps keeps the column's width in the browser, as on Photon. Reduce Motion
  stills a loop in the browser again: the rule that does it had lost to the atomic class that declares the animation, so an
  indeterminate bar kept sweeping, and `tests/e2e/tests/loop-motion.spec.ts` reads the cascade now. A pin on `Curve`'s shape and a test
  that evaluates every curve the vocabulary exposes on both targets hold the two equal. The parity table gains the row
  of Flutter's `ScaleTransition`, `FadeTransition` and `Interval`, DIFFERENT. Proposed and archived through OpenSpec.
