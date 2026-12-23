## 1. The drag

- [x] 1.1 `holdNativeDrag` in `dom/pointer-gesture.ts`, on the host for as long as `followPointer` follows a press.
- [x] 1.2 The arena calls it while any pointer is contested.
- [x] 1.3 Unit tests of both, of the element that keeps its drag, and of a field.
- [x] 1.4 `tests/e2e/tests/native-drag.spec.ts`, since jsdom starts no drag: the board's first card grabbed by itself, by a picture, by a link, and by a picture that asks for the browser's drag. CI runs it in chromium and in firefox.
- [x] 1.5 Proof, on this Mac, over the dashboard sample: it passes in chromium and in firefox. Without the change the picture and the link fail in both.

## 2. What says it

- [x] 2.1 The ledger's entry, and the served runtime's delta.
- [x] 2.2 equantic.tech searched for what this changes.
