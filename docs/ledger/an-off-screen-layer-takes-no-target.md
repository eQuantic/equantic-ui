- **2026-12-05 · An off-screen layer takes no target**: on Photon a group layer nothing of which reaches the surface,
  a group opacity, a backdrop's or an opacity mask below the fold, takes no target and composites nothing, on the GPU
  renderer and on the Reference alike. A display list answers whether a layer reaches a surface
  (`DisplayList.LayerMeetsSurface`), conservatively, from each command's shape under its transform, its stroke, its
  shadow's blur and its clip. A layer across the edge composites as before, and no pixel changes: a golden scene of
  layers across and past the edge, drawn with none skipped, is reproduced exactly on all three backends
  ([#2038](https://github.com/eQuantic/equantic-ui/issues/2038), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
