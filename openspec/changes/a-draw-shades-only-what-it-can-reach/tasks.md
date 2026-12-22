# Tasks

## 1. The bound, in the renderer and both command lists (`eQuantic.UI.Native.Engine*`)

- [x] 1.1 `RhiScissor`, and `IRhiCommandList.Draw` widened to take it; the old signature goes (declared in the change's
      `PublicAPI.Unshipped` file).
- [x] 1.2 `DisplayList.ScissorOf` and `ScissorOfRegion`: a command's reach rounded outward and cut to the surface, empty
      when it reaches nothing, the whole surface when it is not a number.
- [x] 1.3 `RhiRenderer.EncodeRange` hands every draw its scissor and draws nothing for an empty one; a layer's composite,
      a blur level and a backdrop's composite are bounded by what they read.
- [x] 1.4 Metal sets `setScissorRect:` and Vulkan `vkCmdSetScissor` before a draw, only when the rectangle moves.
- [ ] 1.5 Check: the Metal and Vulkan goldens, hashed before and after, are byte for byte the same.

## 2. The test that reads each draw's scissor

- [x] 2.1 `ADrawShadesOnlyWhatItCanReachTests`: a recording device reads the scissor of each draw (a small fill, a
      thousand fills on two surfaces, a command off the surface, a command that reaches everything, one whose reach is
      not a number, a shadow's blur, a layer's composite), and a theory that every pixel the Reference backend paints for
      fifteen kinds of command lies inside the scissor the renderer draws it in.
- [x] 2.2 Check: A/B. With the renderer handing the whole surface, the bounded cases fail; with a reach that leaves out
      a shadow's blur, the theory fails on the shadow.

## 3. Measured

- [x] 3.1 The #2482 program's scenes before and after, on Metal and on Vulkan, written into `design.md`.
- [ ] 3.2 Check: the whole `Native.Engine.Tests` suite and `./scripts/check-openspec.sh`.
