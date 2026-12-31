- **2026-12-31 · Photon lets go of the pictures nobody sees**: a Bug under #3395
  ([#3421](https://github.com/eQuantic/equantic-ui/issues/3421)). A host kept every picture it decoded until the app closed, about
  six megabytes for each photograph a list scrolled past. It keeps what its screen shows, and up to 100 MiB of what it drew last, the
  limits Flutter's cache starts with. A picture no part of the window shows is neither decoded nor drawn, and the renderer keeps no
  more than 32 MiB of what left the screen, since an upload holds the pixels too.
