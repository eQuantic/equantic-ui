- **2026-11-29 · A subtree fades along a gradient of any number of stops, on the web and on Photon, and Cura's azulejo
  is written in C#**: a brand's surface that fades its texture out toward an edge could not be written
  ([#1938](https://github.com/eQuantic/equantic-ui/issues/1938), the second slice of #1042). `OpacityMask(gradient,
  child)` now fades any subtree along a `LinearOpacityGradient` (an angle, its line long enough to touch the corners) or
  a `RadialOpacityGradient` (a centre in fractions of the box and a `RadialExtent`: fractions, dp or one of CSS's four
  sizes), with `OpacityStops` of any number, fixed up as CSS Images 4 fixes them: an offset below an earlier one moves
  up to it, repeated offsets make a hard step, and offsets outside 0..1 stay.
  The web lowers it to one wrapper element carrying `mask-image`, written alike by the server and the runtime's twin.
  Photon draws the subtree into the group layer `BeginLayer` already opens and composites it once through a new
  shader entry, `opacity_mask_composite`, which reads the stops texel by texel from a 2D texture of a new data format,
  `R32Float`, on Metal, Vulkan and the Reference backend, live windows included, and finds the stop at a pixel by a
  binary search: a hundred thousand stops draw within the parity tolerance on all three, and a list longer than the
  4096 × 2048 a texture every device holds is resampled by index, never refused. Every number of a mask is finite and
  at most a million either way, refused naming its parameter on both sides, since a larger one was written on the web
  as `Infinity%`, which drew the subtree unmasked. A mask and a pattern held in a page's state come back as the kind
  they are, since each now names its kind (`GradientKind`, `PatternKind`) and the payload carries it, and on the web a
  mask around a box that paints nothing no longer takes the presses meant for what lies under it in a `Stack`. A decoration that reaches past its
  surface needed no new member, only pins on both targets. Cura's azulejo is written in C# on `/azulejo` and on
  PhotonDesktop's Studio screen, and a new step of CI's samples job holds headless Chrome to the Reference backend's
  goldens: the fade probe's alpha within 2/255, and the hero within 4/255 on 99% of its pixels.
  The design was measured before it was fixed, in Chrome 157 and Firefox 159. The mask's geometry matched the analytic
  opacity within 0.5 to 1/255, a hard stop was exact in both, which is why Photon reads its stops exactly rather than
  from a filtered ramp, and a mask changed no hit test. The browsers blend sRGB-encoded values, where Photon blends in
  linear light, so Cura's dark slabs are held by each target's own golden and fenced from the comparison.
  The node was first called `Masked`, along a `Mask`. It takes WPF's word, `OpacityMask`, because in .NET a mask alone
  is a field's input pattern, and `Mask` stays free for `MaskedInput` (#1966).
  The Vulkan path was proved on Mesa's lavapipe under synchronization validation, in a throwaway run (46267248673)
  whose masked layer, turned mask and live window passed with the validation clean. Fourteen mutations were each caught,
  filtered stops among them, which soften a hard stop by up to 197/255.
  Defects found and filed on the way: a Photon window drew no offscreen layer
  ([#1952](https://github.com/eQuantic/equantic-ui/issues/1952), fixed by #1965); Photon blends translucency in linear
  light ([#1953](https://github.com/eQuantic/equantic-ui/issues/1953)); on the web a `Positioned` past an unclipped
  `Stack` paints over the stack's neighbours ([#1954](https://github.com/eQuantic/equantic-ui/issues/1954)); a Photon
  diagonal gradient ran corner to corner and interpolated its stops straight
  ([#1955](https://github.com/eQuantic/equantic-ui/issues/1955) and
  [#1956](https://github.com/eQuantic/equantic-ui/issues/1956), fixed by #1996); and a page that built a vocabulary
  record with a target-typed `new` hydrated into a `ReferenceError`
  ([#1989](https://github.com/eQuantic/equantic-ui/issues/1989), fixed by #1998). Proposed and archived through
  OpenSpec (`openspec/specs/box-paint`, `openspec/specs/layout`).
