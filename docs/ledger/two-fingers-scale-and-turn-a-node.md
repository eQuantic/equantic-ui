- **2026-12-28 · Two fingers carry, scale and turn any node**: a map or a picture moved with two fingers was an app's own
  arithmetic over a `Listener`, written again for a trackpad, and nobody could zoom it without fingers. `Scalable` wraps any
  child and tells what the fingers did since they began, from one recognizer both targets run (`ScaleGestureRecognizer`), and
  `ScaleReading.ApplyTo` answers the transform that keeps the content under them. One finger stays the list's and the
  button's, and a trackpad's gesture has an arena now, where a swipe is the list's and a pinch is the node's. It zooms with
  plus and minus, and through each platform's reader: UI Automation's `TransformPattern2`, iOS 17's zoom trait, and two named
  actions on macOS and Android. Driving the sample found what no unit test had: the slop was taken off all the fingers at
  once while a system tells them one by one, so two that only carried a plan left it turned by eleven degrees on Android, and
  a slow emulator lost half of a pinch. Each finger has its own slop now, and the movement that goes past it counts whole. It
  also found that content holding a detector was other content at each build, so a loader given one lost its data
  ([#1663](https://github.com/eQuantic/equantic-ui/issues/1663)). Proposed and archived through OpenSpec
  (`openspec/specs/two-finger-scaling`, `openspec/specs/gesture-recognizers`).
