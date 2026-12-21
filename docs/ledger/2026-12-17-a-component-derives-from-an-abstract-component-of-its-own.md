- **2026-12-17 · A component derives from an abstract component of its own**: a component over an abstract component of
  the app's or the library's own compiled and ran in .NET, and its twin broke twice. The derived component wrote
  `super()` whatever its `: base(controller)` handed, so the base never received the controller, and the abstract base
  was written as a concrete class with a `build` that threw, which `tsc` refused beside an abstract member (TS1244) and a
  subclass's `build` (TS2416). eqc now hands `super()` the base clause's arguments as the bound tree binds them, writes an
  abstract component as an abstract class and leaves its `Build` abstract. The spreadsheet's grid and bars now share
  `SheetView`, which holds the lifecycle each declared itself.
  [#2246](https://github.com/eQuantic/equantic-ui/issues/2246)
