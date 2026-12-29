- **2026-12-24 · A control of several nodes is one control, and a button's icon states a look of its own**: only a
  `Pressable` was a control, so a field's label and line could not follow its entry's hover and focus, a theme's slot
  stated one part of a button, and a box inside a disabled control still applied its own hover. `Control` is a node
  that draws nothing, whose boxes take its hover, focus and press, on the web by a selector and on Photon by the
  control's scope; a box follows the nearest control, a `Control` nested in another is a control of its own, and a
  disabled control shows none of its states. `ButtonTheme.Icon` is a look per variant for what leads the label, and
  `MaterialTheme` states Material's disabled icon ink there. Proposed through OpenSpec
  (`a-part-takes-its-look-for-its-controls-state`), under
  [#2602](https://github.com/eQuantic/equantic-ui/issues/2602).
