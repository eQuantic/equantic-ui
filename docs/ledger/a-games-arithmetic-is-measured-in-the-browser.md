- **2026-12-27 · A game's arithmetic, measured before the real-time 3D epic is built**: a vehicle's physics and an engine's
  sound in .NET, transpiled, and written by hand in JavaScript, in Chrome, Firefox and WebKit
  ([#3213](https://github.com/eQuantic/equantic-ui/issues/3213)). An app's simulation can be C# in a browser: 21 vehicles
  take at most 1.3% of a frame. Typed arrays change nothing (5% less to 6% more), so
  [#1628](https://github.com/eQuantic/equantic-ui/issues/1628) does not come first. What costs is the shape of the
  JavaScript, a function for each `array[i] += v` and fields declared with no value, which together make the sound 2.8
  times slower in Chrome ([#3249](https://github.com/eQuantic/equantic-ui/issues/3249)). Two of the first figures were wrong
  because of the instrument: WebKit kept the module of an earlier run, whose address never changes, and ran a page outside
  the screen at a background pace, 141 ms for 15. The view now keeps nothing, and the page refuses to measure while hidden.
