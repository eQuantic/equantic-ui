- **2026-12-22 · A chord with Option names the key**: on a Mac a `Shortcut` with Option and a letter never answered,
  on the web or on Photon, because the press was compared by the character it types, and ⌥⌘C types `ç`. A press has
  two names now, the character typed and the key Option changed it from, and a chord answers to the first and then to
  the second, so a German keyboard's ⌥⌘5 is still the bracket it types. Photon asks AppKit and UIKit for the key, and
  the web reads `keyCode` for a letter or a digit, which follows the layout where `code` does not, and for punctuation
  what Option typed, since a browser gives a German Ü the number of the bracket. It does so on an Apple keyboard
  alone: AltGr on Windows arrives as Ctrl and Alt and types ordinary letters. The same line of the Mac shell named a press with
  Control by its control character, so the editor's ⌃G and ⌃J never answered in a window, and do now. The code
  editor's keymap drops the second spelling of its brackets
  ([#2629](https://github.com/eQuantic/equantic-ui/issues/2629)).
