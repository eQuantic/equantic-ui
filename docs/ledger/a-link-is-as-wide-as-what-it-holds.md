- **2026-12-30 · A link in a browser is as wide as what it holds**: an anchor is a block, so a `Link` in a box 240 wide around a
  drawing 60 wide was 240 wide and followed a press in the empty part, where Photon laid it out at 60
  ([#3252](https://github.com/eQuantic/equantic-ui/issues/3252)). No CSS value hugs in a block and stretches in a column, so the
  lowering says it: whether what holds a node gives it a width is carried down both walks, as Photon carries its stretch, and a
  link says `fit-content` where nothing does, never past its room. The browser and Photon are held to the same widths. Proposed and
  archived through OpenSpec (`openspec/specs/links`)
