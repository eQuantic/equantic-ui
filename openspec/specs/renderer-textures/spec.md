# renderer-textures Specification

## Purpose
How long the shared renderer keeps a raster on the GPU after it was last drawn, and what a backend
does when it has no room for one more, so that what an app holds follows what is on its screen.

## Requirements

### Requirement: The renderer keeps uploaded what is drawn

The shared renderer SHALL release the GPU texture of a raster that went undrawn for more than thirty
whole frames, on every backend, and SHALL upload it again when a later frame draws it. A raster drawn
in every frame SHALL be uploaded once. A release SHALL happen as a frame starts, before anything is
encoded. A frame SHALL release no more than sixty-four rasters, or as many as the frame before it
uploaded when that is more, so that what the renderer holds stays bounded however many new rasters
each frame draws.

#### Scenario: A thousand rasters, one a frame

- **WHEN** a renderer draws a thousand frames into a window's frame target, each drawing one raster no
  other frame draws
- **THEN** it holds the last thirty or so, not a thousand

#### Scenario: A raster drawn every frame

- **WHEN** one raster is drawn in each of three hundred frames, beside one that changes every frame
- **THEN** it is uploaded once

#### Scenario: A raster that comes back

- **WHEN** a raster is drawn, left out of exactly thirty frames, then drawn again
- **THEN** it is uploaded once; left out of thirty-one, it is uploaded a second time

#### Scenario: A live texture

- **WHEN** a raster's version moves two hundred times, drawn in each frame
- **THEN** the renderer holds one texture for it throughout

#### Scenario: A screen left

- **WHEN** a frame draws two hundred rasters and the frames after it draw none of them
- **THEN** the first frame to find them away for longer than they are kept releases sixty-four, and
  four frames later none of them is held

#### Scenario: More new rasters a frame than the share

- **WHEN** each of five hundred frames draws a hundred rasters no other frame draws
- **THEN** the renderer holds the last thirty frames' worth or so, not all fifty thousand

#### Scenario: Every way into the encoder

- **WHEN** a window's frame target draws a thousand frames through `Render`, which is now the one way into the
  renderer, each with a raster no other frame draws
- **THEN** each one counts as a frame, and the renderer holds the last thirty or so of their rasters

### Requirement: A released texture leaves the device

A backend SHALL give back the device memory of a texture the renderer released, and SHALL keep a
texture alive until the work it already submitted that reads it is done. The renderer's count of
frames SHALL NOT be what that safety rests on.

#### Scenario: Four hundred rasters on Metal

- **WHEN** a Metal backend renders four hundred frames, each with a new 256 by 256 raster
- **THEN** the device's allocated size grows by less than a quarter of what keeping them all costs

#### Scenario: Frames still in flight on Metal

- **WHEN** a Metal backend commits four hundred such frames without waiting for any, then waits
- **THEN** every frame was drawn, and the device's allocated size grew by less than a quarter of what
  keeping their rasters costs

### Requirement: A full descriptor pool is not the end of the process

The Vulkan backend SHALL take a descriptor set from a new pool when the pool it asked answers that it
has no room, by either code Vulkan answers for it, and SHALL treat any other failure of the allocation
as an error.

#### Scenario: The codes

- **WHEN** `vkAllocateDescriptorSets` answers `VK_ERROR_OUT_OF_POOL_MEMORY` or `VK_ERROR_FRAGMENTED_POOL`
- **THEN** the pool is read as full, and success or any other error is not

#### Scenario: A text that changes for a minute on Android

- **WHEN** an app on the Android emulator draws a text whose content changes every 16 ms for a minute
- **THEN** it keeps running, having drawn more than a thousand different texts

#### Scenario: More texts on screen than one pool holds

- **WHEN** an app on the Android emulator draws 1,296 different texts in one frame
- **THEN** the 1,025th set comes from a second pool and the screen is drawn, and the same screen left
  and opened again is drawn from the sets its release gave back

### Requirement: The renderer keeps the targets its frames draw into

The shared renderer SHALL take the render targets a frame draws its own passes into (a group's layer, a backdrop's
content, its blur and the blur's levels) from a pool keyed by size and kept across frames, creating one only when the
pool has none of that size free. It SHALL release a pooled target no frame rented for more than thirty whole frames, and
every pooled target when a frame's surface size differs from the frame before it. Disposing the renderer SHALL release
the pool.

#### Scenario: A layer drawn every frame

- **WHEN** a frame with one layer is drawn a hundred times at the same size
- **THEN** the device creates one render target

#### Scenario: The layers of one frame

- **WHEN** a frame holds a layer inside a layer, or three layers side by side, and is drawn fifty times
- **THEN** the device creates two render targets, or three

#### Scenario: A backdrop drawn every frame

- **WHEN** a frame with a backdrop blur is drawn fifty times after its first
- **THEN** no target is created after the first frame's

#### Scenario: A target that is not rented again

- **WHEN** a frame with one layer is followed by thirty frames without one, and one more
- **THEN** its target is still held; followed by thirty-one, it is released

#### Scenario: A window being resized

- **WHEN** thirty frames with a layer are drawn, each at a new size
- **THEN** the renderer holds one target

### Requirement: What left the screen is bounded in bytes

The shared renderer SHALL release, as a frame starts, the rasters the frame before it did not draw, the longest undrawn first, until
those it keeps hold no more than 32 MiB. It SHALL never release for this one that the frame before it drew.

#### Scenario: Photographs flung past

- **WHEN** twenty rasters of four mebibytes are drawn one a frame, beside one drawn in every frame, and two frames more draw that one alone
- **THEN** the renderer holds it and the last eight, drawing one of the eight again uploads nothing, and the first of the twenty is uploaded
  a second time when it is drawn again
