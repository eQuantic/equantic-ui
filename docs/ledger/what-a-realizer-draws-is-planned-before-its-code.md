- **2026-12-19 · What a realizer draws is planned before its code: the style primitives a design system needs**:
  feature [#2451](https://github.com/eQuantic/equantic-ui/issues/2451) of epic
  [#1035](https://github.com/eQuantic/equantic-ui/issues/1035) gains its plan under `docs/design-systems/`. The plan
  measures the start (a hover's foreground was already delivered by #614 while #498 stayed open, Photon draws neither
  a box's own blur nor a gradient's third stop, a shadow has no horizontal offset and cannot be drawn inside its box,
  and nothing fails when a realizer skips a style member), reads each author's shadows, borders, materials and states
  in its own token files, lists twenty gaps with the structural change that closes each, and slices the feature into
  eighteen issues. The first is the instrument the rest are measured by, proposed as the OpenSpec change
  `every-style-member-reaches-every-realizer`: a suite that enumerates the style vocabulary by reflection and fails
  when a realizer draws a member no differently from its default ([#2538](https://github.com/eQuantic/equantic-ui/issues/2538)).
