- **2026-12-21 · On Metal and Vulkan a draw shades only the pixels its command can reach**: every draw of a Photon
  frame was a fullscreen triangle with no scissor, so a thousand fills of a 4 by 4 square cost a thousand passes over
  the whole surface (on Metal 3.7 ms at 640 by 400 and 48.8 ms at 2560 by 1600, and now 1.2 and 1.3).
  `IRhiCommandList.Draw` now takes an `RhiScissor`, which the shared renderer reads from the reach `DisplayList`
  already computes for its layers, rounded outward and cut to the surface; a command that reaches no pixel is not
  drawn and one that reaches everything stays whole. The Reference backend is unchanged and the goldens are byte for
  byte what they were on Metal and on Vulkan (run locally through MoltenVK: CI runs no Vulkan). A test reads each
  draw's scissor and checks that every pixel the Reference paints for sixteen kinds of command lies inside it, and
  another draws on a real Metal and a real Vulkan pass to check that nothing lands outside. Closes
  [#2608](https://github.com/eQuantic/equantic-ui/issues/2608); unblocks #2482 and #712. Proposed and archived through
  OpenSpec (`openspec/specs/frame-passes`).
