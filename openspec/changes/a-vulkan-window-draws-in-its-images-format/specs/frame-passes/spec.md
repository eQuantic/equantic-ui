## ADDED Requirements

### Requirement: A window draws in its image's format, and the validation layer reports nothing

A Vulkan pass SHALL bind the pipelines made for the format of the target it draws into, and every pipeline SHALL be
made at device init for each format a pass may draw into, the offscreen RGBA and each format a swapchain may pick. A
presented image's render pass SHALL be compatible with every pipeline, and each swapchain image SHALL have its own
semaphore for the present to wait on. A swapchain SHALL let go of its images only once its presents are done. A
window's frames, driven on a real device under the Khronos validation layer, SHALL leave the layer with nothing to
report.

#### Scenario: A BGRA image

- **WHEN** a window's frame draws into a BGRA image, as a swapchain that picked BGRA hands one over
- **THEN** the frame is drawn, and the validation layer reports nothing

#### Scenario: A swapchain's frames

- **WHEN** a swapchain on a surface with no window presents three frames
- **THEN** each is presented, and the validation layer reports nothing

#### Scenario: A swapchain rebuilt right after it presented

- **WHEN** a swapchain presents twice, is rebuilt at another size, presents again and is disposed
- **THEN** every frame is presented, and the validation layer reports nothing

### Requirement: A frame that throws leaves the device and the window ready for the next one

Every pass SHALL be disposed once it is done with, and a pass disposed before it is submitted SHALL be abandoned:
what it opened is ended, and nothing it recorded runs. A window frame that throws before its last pass is submitted
SHALL leave the image it acquired for the next frame to draw into, and a swapchain rebuilt or disposed SHALL leave no
semaphore signalled.

#### Scenario: A pass that throws on Vulkan

- **WHEN** a frame throws in the middle of a pass, and the next frame draws
- **THEN** the next frame is drawn, and the validation layer reports nothing

#### Scenario: A window frame that throws after its acquire

- **WHEN** a window's frame throws in its last pass, after its image was acquired, and the next two frames draw
- **THEN** both are presented, and the validation layer reports nothing

#### Scenario: A swapchain rebuilt after a frame threw

- **WHEN** a window's frame throws in its last pass, the swapchain is rebuilt, and the next frame draws
- **THEN** it is presented, and the validation layer reports nothing

#### Scenario: A pass that throws on Metal

- **WHEN** a drawable's frame throws in the middle of a pass, and the next frame draws
- **THEN** the process goes on, and the next frame is drawn
