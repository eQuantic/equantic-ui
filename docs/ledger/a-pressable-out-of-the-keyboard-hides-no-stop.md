- **2026-12-22 · A pressable out of the keyboard hides no stop**: a Bug under #2498
  ([#2646](https://github.com/eQuantic/equantic-ui/issues/2646)), found by the review of #2632. A `Pressable` with
  `CanRequestFocus = false` around a button that may take the keyboard was two controls on the web and one on Photon, and
  the two answered differently. Tab reached the button on the web and nothing on Photon, where the wrapper hid every stop
  inside it and was none itself. A press on the button ran both presses on the web and the button's alone on Photon. That
  press left the keyboard where it was on the web, because the wrapper cancelled every press inside it, and moved it on
  Photon. Such a wrapper now lends itself to the one control it holds, as any other does (#2319, #2494): one button, one
  Tab stop, every press from the button out. The control answers for the keyboard, and what the wrapper shows around it,
  another wrapper inside it included, still leaves the keyboard where it is, which is what the wrapper asked for. Flutter
  keeps the same line: `canRequestFocus` says nothing of a node's descendants. The web's rule for a press that moves no
  keyboard, which an open panel had to itself, is now one function both use. Proposed and archived through OpenSpec
  (`openspec/specs/screen-reader-parity`).
