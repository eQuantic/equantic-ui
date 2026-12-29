- **2026-12-26 · A control's size states its whole look, and there is a fifth size**: a slice of #2452
  ([#2570](https://github.com/eQuantic/equantic-ui/issues/2570)). `ControlsTheme` states each size's type,
  icon, shape and pressed shape as a part look, its outline's width and the size a control takes when none
  is stated; `SizeVariant` gains `XSmall`, and no lookup by size answers for a value it does not name.
  `LabelSize`, `Icon` and `Radius` are gone. `PhotonTheme` states what it drew, and `MaterialTheme` states
  Material's five button sizes, the small one by default.
