- **2026-11-30 · An image on Photon follows its dark artwork, and a decoded image is counted wide**: Photon draws an
  `Image`'s `DarkSource` in dark mode and its `Source` otherwise, as the web does, and a mode switched with the window
  open draws the other. A decoded image's RGBA bytes are counted once, by `RgbaImage.ByteCount`, in a type no product
  overflows, and an image an array cannot hold is refused with its size before anything is allocated; the CoreGraphics
  and WIC loaders, which counted in `int` and could decode short, ask it
  ([#1945](https://github.com/eQuantic/equantic-ui/issues/1945), [#1949](https://github.com/eQuantic/equantic-ui/issues/1949),
  under [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)). Proposed and archived through OpenSpec
  (`openspec/specs/native-images`).
