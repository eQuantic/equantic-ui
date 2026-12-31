- **2026-12-31 · Photon draws pictures on Android**
  ([#302](https://github.com/eQuantic/equantic-ui/issues/302)). The Android shell gave its host no image loader, so an
  `Image`, an `Avatar`'s picture and an `ImagePattern` drew nothing there and nothing said so. `AndroidImageLoader` decodes
  through the system's `BitmapFactory`, straight sRGB, the size counted from the header first. Core Graphics, WIC and it are
  held to one table of pictures, and Android's runs on a device: `scripts/check-android-pictures.sh` opens an app of the
  tests' own, reads what its loader answered and counts the colours of the screen, and the merge queue runs it on an
  emulator of Android 8, the oldest the shell runs on. The table found what reading the documentation had not: a PNG of
  sixteen bits a channel comes in half floats whatever is asked, holding linear light on Android 9 and the encoded colour
  on Android 16, and Android 8 leaves a GIF in its palette.
