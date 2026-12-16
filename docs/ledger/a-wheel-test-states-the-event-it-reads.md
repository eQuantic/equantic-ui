- **2026-12-15 · The Mac wheel's tests state the event they read**: `MacWheelTests` once read a three-line notch that
  moved nothing, in one full suite on a loaded Mac ([#2167](https://github.com/eQuantic/equantic-ui/issues/2167)). Quartz
  computes a scroll event's line and point deltas from the window server's state as it makes the event, and AppKit
  reads a wheel's travel from those fields alone: written to zero, they read as the same notch of `-0` the suite met,
  and nothing else changes what AppKit reads. So each case now writes into the event the deltas it means, reads them
  back before AppKit does, and a new case has Quartz make a notch with no lines and still reads three. The reader was
  left as it is: it reads `scrollingDeltaY`, as Flutter's macOS embedder does, and a notch whose event carries no lines
  moves nothing anywhere. The Mac tests ran 15 times beside eight busy processes without a failure.
