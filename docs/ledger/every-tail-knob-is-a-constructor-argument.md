- **2026-12-27 · A factory's knob is its constructor's argument, for 25 types.** A factory could reach a knob by a tail of
  its own, a property it set after `new`, so the initializer stayed a second door to it: `new Slider(value) { Max = 900 }`
  compiled beside `Slider(value, max: 900)`. The knobs of `Canvas`, `CameraPreview`, `Listener`, `RawGestureDetector`,
  `ContextTarget`, `DropTarget`, `Sortable`, `SortableItem`, `DropZone`, `DragItem`, `TableViewport`, `TableView`,
  `Progress`, `LiveRegion`, `Group`, `Semantics`, `ExcludeSemantics`, `Switch`, `Slider`, `RadioGroup`, `ProgressBar`,
  `Menu`, `ContextMenu`, `TextInput` and `Spreadsheet` are constructor parameters after the ones each had, the properties read-only, and
  the factories set nothing but the node's key after `new`. The layout nodes (#2146) and the engines' surfaces (#2150) are
  what is left. The tails' two checks read initializers, so a knob that became an argument left them, and two checks take
  their place: every argument of every factory is varied alone and read back from the property it is named for, and a
  node's hand-written twin takes its C# constructor's parameters by name and in order. Nothing draws differently
  ([#2350](https://github.com/eQuantic/equantic-ui/issues/2350)). Proposed and archived through OpenSpec
  (`openspec/specs/component-factories`).
