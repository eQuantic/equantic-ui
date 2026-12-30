- **2026-12-30 · Android keeps what was typed around a tap** ([#3374](https://github.com/eQuantic/equantic-ui/issues/3374)):
  with an app slow to draw, a tap on another field lost the letters typed before it, because Android hands a view its touch ahead of
  the letters waiting for the main thread. A touch now takes its turn among them, at the moment the finger landed or lifted. The
  keyboard also follows the caret without waiting for the frame, and what it typed since the tap is typed in the field that was
  pressed. Starting an Android keyboard over drops what is typed until it hears, so after a tap answered late it waits for a pause.
  iOS had the same loss by another road (#3371).
