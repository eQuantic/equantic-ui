- **2026-12-21 · A colour token states a pair at each contrast level its language defines**: `ContrastLevel.Medium`
  is appended (value 2, never an order) and `ColorToken.WithMedium` states the middle pair beside `WithMore`, in either
  order. A level a token does not state answers the nearest one it does (Medium its More pair, More its Medium pair,
  then Standard), a pair is kept as stated, and two tokens are equal when they paint the same at every level.
  `WithOpacity`, `MidpointWith` and `ReferenceTones` derive all six legs through one constructor, and a token crosses
  with the fewest legs that say it, in the serializer, the theme's JSON and the generated design system, so PhotonTheme's
  JSON and the generated file are byte for byte what they were. Android maps its contrast setting as Material
  Components does, `More` from 2/3 and `Medium` from 1/3; an emulator on Android 16 read `Medium`, `More` and
  `Standard` at 0.5, 1 and 0, and with `> 0` kept it read `More` at 0.5. Photon paints the level's own pair through
  the one `Resolve`, and the web, where no browser reports a middle level, writes Standard and More only. The
  samples' brand inks state a Medium pair. Each guard failed on the wrong code it names. Proposed and archived through
  OpenSpec (`openspec/specs/design-system`, `openspec/specs/system-settings`), under
  [#2480](https://github.com/eQuantic/equantic-ui/issues/2480); Material's own medium and high schemes are
  [#2582](https://github.com/eQuantic/equantic-ui/issues/2582) and the person's own palette
  [#2583](https://github.com/eQuantic/equantic-ui/issues/2583).
