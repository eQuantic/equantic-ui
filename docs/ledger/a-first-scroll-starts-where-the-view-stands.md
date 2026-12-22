- **2026-12-22 · A view opened at an offset scrolls from there, not from the top**: a Bug under #2498
  ([#2631](https://github.com/eQuantic/equantic-ui/issues/2631)). On Photon the first wheel notch, or line or page by
  the keyboard, of a `ScrollView` built with an `Offset` of its own jumped to the top of the content and glided down:
  the clock took the target from the view's offset and the start from what its position kept, which is nothing until
  the view has been moved. The glide writes where it starts. A notch that moves nothing writes nothing, so an offset
  the app gives the view later still moves it. Proposed and archived through OpenSpec (`openspec/specs/scrolling`).
