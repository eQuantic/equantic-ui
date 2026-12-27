- **2026-12-26 · An image takes the width it is given, and its height follows before the file arrives**: `Image` took two
  numbers, so a photograph could not follow its column without CSS. Its sizes are `SizeValue`s now, with an `aspectRatio`,
  its source an `ImageSource` that states the file's size, and the web build writes the `Images` catalog from the headers of
  the pictures under `wwwroot`. The web writes the box before the file arrives, Photon measures it in the room it is given,
  an email writes pixels, and a box that needs an aspect nobody states is refused, by the build too where the address is a
  constant (EQ3109). A width that fills a parent sized by its content still moves when the file arrives
  ([#682](https://github.com/eQuantic/equantic-ui/issues/682)). Proposed through OpenSpec
  (`an-image-takes-the-width-it-is-given`).
