- **2026-12-21 · On Metal and Vulkan a draw shades only the pixels its command can reach**: every draw of a Photon
  frame was a fullscreen triangle with no scissor, so a thousand fills of a 4 by 4 square cost a thousand passes over
  the whole surface (3.75 ms at 640 by 400, 62.8 ms at 2560 by 1600). `IRhiCommandList.Draw` now takes an `RhiScissor`,
  which the shared renderer reads from the reach `DisplayList` already computes for its layers, rounded outward and cut
  to the surface; a command that reaches no pixel is not drawn and one that reaches everything stays whole. The
  Reference backend is unchanged and the goldens are byte for byte what they were on Metal and on Vulkan (run locally
  through MoltenVK: CI runs no Vulkan). A test reads each draw's scissor and checks that every pixel the Reference
  paints for fifteen kinds of command lies inside it. Closes [#2608](https://github.com/eQuantic/equantic-ui/issues/2608);
  unblocks #2482 and #712. Proposed and archived through OpenSpec (`openspec/specs/frame-passes`).
