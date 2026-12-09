## 1. Measure (#1963, #1964, #2139)

- [x] 1.1 A window's frame loop on a surface with no window, under the validation layer: what it reports
- [x] 1.2 A frame that throws mid-pass, then the next, on Vulkan and on Metal

## 2. Draw in the image's format

- [x] 2.1 A pass binds the pipeline made for its target's format, and the registry makes every pipeline for each format a pass may draw into
- [x] 2.2 One subpass dependency for a sampled target's pass and a presented image's
- [x] 2.3 A render semaphore per swapchain image, and a swapchain waits for its presents before its images go

## 3. Survive a frame that throws

- [x] 3.1 `IRhiCommandList` is `IDisposable`, the renderer disposes every pass, and a pass disposed unsubmitted is abandoned on Vulkan and Metal
- [x] 3.2 A window frame that throws keeps its image for the next frame, and a resize or a dispose waits on its semaphore

## 4. Proof, documentation and the suites

- [x] 4.1 `VulkanValidation` and `HeadlessSurface`, internal, for the tests
- [x] 4.2 `AVulkanWindowDrawsInItsImagesFormatTests` and `AFrameThatThrowsMidPassTests`, each piece of the fix failing alone
- [x] 4.3 A ledger entry under `docs/ledger/`
- [ ] 4.4 Every test project of the solution with the Conformance suite in full, each read by its exit code
