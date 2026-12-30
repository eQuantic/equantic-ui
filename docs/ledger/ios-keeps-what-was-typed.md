- **2026-12-30 · iOS keeps what was typed quickly** ([#3371](https://github.com/eQuantic/equantic-ui/issues/3371)):
  a sentence typed as the keyboard opened ended as its first word, because UIKit put its first correction over every word that
  followed, as it does in any text view focused by code. The shell now refuses a correction that only takes back what was typed
  after it. It also follows a touch to another field without waiting for the frame, and reads back what UIKit types while a field's
  state is being written, so with an app slow to draw each letter reaches the field that had the caret when it was typed.
