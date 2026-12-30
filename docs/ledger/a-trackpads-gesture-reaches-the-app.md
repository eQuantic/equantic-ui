- **2026-12-28 · Two fingers on a trackpad reach the app as a gesture**: a swipe, a pinch and a turn of the hand were a
  mouse's wheel or nothing, so a viewer could not orbit with one and zoom with the other. A `Listener` hears them through
  Flutter's three pan-zoom events, with the pan, the scale and the rotation since the gesture began, and a listener that
  asks for none hears the swipe as a scroll, once either way. macOS says it in its phased events. Windows, measured with a
  touchpad it makes itself, tells each finger to a window that asks since 11 24H2, and presses the Control key itself to
  make a pinch, which scrolled the list under it. A browser sends one event for the three, and what tells them apart was
  measured in Chrome at four zooms of the page: `wheelDelta` beside the delta for a trackpad, `ctrlKey` with no key pressed
  for a pinch, and the notch's own size for the page's zoom, which divides both. A pinch over such a listener leaves the
  page at its size, and one over a table, which scrolled its grid, zooms the page again. A type of the app with a method
  named `Then` turned out to be a promise to JavaScript (#3271), and the tablets' trackpads are #3272
  ([#1662](https://github.com/eQuantic/equantic-ui/issues/1662)). Proposed and archived through OpenSpec
  (`openspec/specs/raw-pointer`).
