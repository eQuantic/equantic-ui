# Tasks

## 1. The frame's time

- [x] 1.1 The host, the layout and emit passes, and every clock take the frame's time as a `double`
- [x] 1.2 `FrameTick.TimeMs` is a `double`
- [x] 1.3 The macOS, iOS, Android and Windows shells hand it as their platform gives it

## 2. Proof

- [x] 2.1 `AFrameTimeKeepsItsPrecisionTests` passes, and each reader fails with its own clock narrowed again
- [x] 2.2 The native suite passes, with no golden moved
- [x] 2.3 The iOS and Android shells compile

## 3. Documentation

- [x] 3.1 The wiki's Upgrading in the two languages it is written in, and Capabilities in five, on this branch's name
- [x] 3.2 The ledger
- [x] 3.3 The public API's file of this change
