- **2026-12-31 · On Photon, a photograph stands the way up its file says**
  ([#3072](https://github.com/eQuantic/equantic-ui/issues/3072)). A camera stores what its sensor read and states how it was
  held. No platform's decoder turns the pixels by it, and no loader of ours asked, so a photograph taken with the phone
  upright lay on its side on Apple, Windows and Android, in a place `Images` had sized for it upright. One reading of the
  orientation in the engine now serves the three loaders, the build and the size a picked picture says, and one turn of the
  pixels serves the three loaders. Which files turn is what browsers were measured doing: a JPEG whose EXIF comes after its
  frame header does, which the build had missed, a PNG whose chunk comes after its data does not, and neither does a WebP,
  though ImageIO says it should. An iPhone's HEIF keeps its turn in its container, where the platform that decodes it is asked.
