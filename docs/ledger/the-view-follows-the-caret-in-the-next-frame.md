- **2026-12-27 · The view follows the caret in the frame after the key**: a Task under #419
  ([#3146](https://github.com/eQuantic/equantic-ui/issues/3146)). In a browser the code scrolled to a caret a key had moved
  two frames after it was written, so a jump to the end of a file showed the old lines and no caret for 33 ms, and a second
  look 48 ms later took a reader who had scrolled back to it. It scrolls once the pass is written, after the scrolls the pass
  asked for, and the next frame shows the lines.
