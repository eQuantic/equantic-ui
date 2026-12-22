# Tasks

## 1. The rule

- [x] 1.1 `DisplayList.LayerMeetsSurface` answers from the commands: shape under transform, stroke, blur, the edge's
  anti-aliasing (half a pixel at the average scale, and one device pixel), clip, and a masked layer's own rect
- [x] 1.2 A box that is not a number, and a scope that never ends, reach everything

## 2. The renderers

- [x] 2.1 The GPU renderer's phase one takes no target for a layer that reaches nothing, nor for the layers inside it
- [x] 2.2 Its encoder composites nothing of a skipped layer
- [x] 2.3 The Reference takes no surface for it

## 3. Proof

- [x] 3.1 Eight scenes past a window take no target and no pass; seven across its edge take one each; a replayed layer
  is read where its offset puts it
- [x] 3.2 On the Reference, layers past the surface take no surface and leave the picture as it is without them
- [x] 3.3 A golden scene of layers across and past the edge, generated with no layer skipped, is reproduced exactly;
  every other golden holds, and Metal and Vulkan match the Reference on it
- [x] 3.4 With no layer skipped the counts and the Reference's surfaces fail; a shadow's reach without its blur fails
  the counts and the golden

## 4. Documentation

- [x] 4.1 One entry under `docs/ledger/`
