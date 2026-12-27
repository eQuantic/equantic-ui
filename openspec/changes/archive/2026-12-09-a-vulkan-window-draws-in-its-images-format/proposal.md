## Why

Closes #1963 and #1964, Bugs under #1587, and #2139, a Bug under #2069: a Photon window's frame loop on Vulkan, and
on Metal one of its failures, did what the validation layer refuses or what aborts the process.

- **#1963.** A Vulkan pass bound every pipeline made for the offscreen RGBA, whatever its target. A swapchain takes
  BGRA where its surface offers it first, and a pipeline is compatible only with a render pass whose attachment has
  its format. Driving a window's frame loop under the Khronos validation layer, on a surface with no window, found
  two more defects of the same path: a presented image's render pass carried a subpass dependency of its own, so even
  an RGBA window bound pipelines its pass did not accept (`VUID-vkCmdDraw-renderPass-02684`), and one render
  semaphore served every swapchain image while the presentation engine could still be using it
  (`VUID-vkQueueSubmit-pSignalSemaphores-00067`). And a resize or a dispose right after a present destroyed the
  images and the swapchain the present was still using (`VUID-vkDestroySwapchainKHR-swapchain-01282`), found in
  review.
- **#1964.** A pass that threw was left open: the Vulkan device refused every pass after it as one already open, and
  a window's acquire semaphore stayed signalled, so the next acquire was forbidden
  (`VUID-vkAcquireNextImageKHR-semaphore-01286`). The frame loop never drew again.
- **#2139.** On Metal, the encoder of a pass that threw was released unended, and the process aborted ("Command
  encoder released without endEncoding").

## What Changes

Nothing an app writes changes. A window draws, and draws again after a frame that threw.

- A pass is `IDisposable` (`IRhiCommandList`). The renderer disposes every pass, and one disposed unsubmitted is
  abandoned: its Vulkan command buffer is freed unsubmitted and the device takes the next pass, and its Metal encoder
  is ended and its command buffer never committed.
- A Vulkan pass binds the pipeline made for its target's format, and the registry makes every pipeline for each
  format a pass may draw into (`VulkanDevice.TargetFormats`: the offscreen RGBA and the BGRA a swapchain may pick) at
  init (D5). The swapchain picks only among those.
- Both Vulkan render passes, a sampled target's and a presented image's, carry the same subpass dependency.
- Each swapchain image has its own render semaphore, and a swapchain waits for its queue, presents included, before
  anything of it goes on a resize or a dispose.
- A window frame that throws before its last pass is submitted keeps its image, its acquire semaphore still signalled,
  and the next frame draws into it. A resize or a dispose waits on that semaphore before the image goes.
- For the proof, a Vulkan device built to be validated keeps what the validation layer reports
  (`VulkanValidation`, a debug-utils messenger), and a swapchain can be made on a surface with no window
  (`VK_EXT_headless_surface`). Both are internal.

## Capabilities

### Modified Capabilities

- `frame-passes`: a window draws in its image's format and under the validation layer silent, and a frame that throws
  leaves the device and the window ready for the next one.

## Impact

- `AVulkanWindowDrawsInItsImagesFormatTests` and `AFrameThatThrowsMidPassTests` run on a real device, MoltenVK here,
  under the validation layer, whose reports must be empty, and on Metal.
- `IRhiCommandList` gains `IDisposable` on the experimental native surface.
