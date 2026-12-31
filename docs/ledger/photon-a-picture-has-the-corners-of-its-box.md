- **2026-12-31 · On Photon a picture has the corners of the box that clips it**: a Bug under #3395
  ([#3422](https://github.com/eQuantic/equantic-ui/issues/3422)). A clip inside another kept the corners of the innermost, and a picture
  that covers its box clips itself, so it stood square in a round one. Each corner is now the rounder of the two, inside the box's
  border, as a browser draws it: the shared scene is within 8 levels of Chrome's at every pixel. The selected line of a menu, of a
  formula's list and of a code list no longer runs over the round frame. Beside it, what fades out draws its own texts and pictures,
  where it drew those its place in the frame's table named.
