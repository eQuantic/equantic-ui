- **2026-12-09 · A Photon window draws in its image's format, and survives a frame that throws**: driven on a real
  device under the Khronos validation layer, on a surface with no window, a Vulkan window's frame loop broke five of
  Vulkan's rules: every pass bound the pipelines made for the offscreen RGBA, whatever its image's format; a presented
  image's render pass carried a dependency no pipeline was made for; one render semaphore served every image; a resize
  right after a present destroyed images the present still used; and a frame that threw left its pass open and its
  acquire semaphore signalled, so the frame loop never drew again. On Metal, the unended encoder of a pass that threw
  aborted the process. A pass is `IDisposable` now and one disposed unsubmitted is abandoned, pipelines exist for
  every format a pass may draw into, each image has its semaphore, a swapchain waits for its presents before its
  images go, and a window frame that throws leaves its image to the next one
  ([#1963](https://github.com/eQuantic/equantic-ui/issues/1963), [#1964](https://github.com/eQuantic/equantic-ui/issues/1964),
  [#2139](https://github.com/eQuantic/equantic-ui/issues/2139)). Proposed and archived through OpenSpec
  (`openspec/specs/frame-passes`).
