# frame-passes Specification

## Purpose
How the shared renderer draws a frame on Photon's GPU backends: its group-opacity layers, its backdrops and its last
pass, through one entry, so a window shows what the same frame shows offscreen, where the goldens draw it.

## Requirements

### Requirement: A window frame runs every phase an offscreen frame runs

The shared renderer SHALL draw every frame through one entry, `RhiRenderer.Render(DisplayList, IRhiFrameTarget)`, on a
window and offscreen alike: each group-opacity layer into a target of its own, innermost first, then each backdrop
outside a layer as a split of the frame, then the last pass into the frame target, compositing each layer once. The
Metal backend's drawable path and the Vulkan backend's swapchain present SHALL take that entry. A window SHALL show the
pixels the same frame shows offscreen.

#### Scenario: A group's opacity on a window

- **WHEN** a group at half opacity holds two opaque squares that overlap, over white, and a window draws it on Metal or
  on Vulkan
- **THEN** where the squares overlap is the colour of where only one is, within one level

#### Scenario: A backdrop on a window

- **WHEN** a backdrop blur of radius 6 covers the middle of a page of two-pixel black and white stripes, and a window
  draws it on Metal or on Vulkan
- **THEN** the stripes inside the glass vary by less than a quarter of their contrast outside it

#### Scenario: A window shows what the goldens see

- **WHEN** the same frame is drawn through a window's path and offscreen, on the same device
- **THEN** the two readbacks are byte for byte equal

### Requirement: Every pass before the last is finished before the last begins

The renderer SHALL submit each pass that draws a layer, a backdrop's content or a level of its blur, and SHALL have it
finished, before the frame's last pass begins. The Vulkan device SHALL wait for its queue after each submission, so a
window's pass reads its layers finished.

#### Scenario: The order of a window's passes

- **WHEN** a frame with two layers inside two others is drawn into a window's frame target
- **THEN** all four layer passes are submitted before the window's pass begins, and the window's pass is the last one
  begun and submitted

### Requirement: A layer scope that ends before it begins is refused

The display-list builder SHALL refuse a `PopLayer` with no layer open, and SHALL count the layers a `Replay` opens and
closes, so that `Build` refuses a replay that leaves one open. The encoder SHALL fail on a layer scope that has no target
rather than draw its children at the group's alpha.

#### Scenario: A pop with no layer open

- **WHEN** `PopLayer` is called on a builder with no layer open
- **THEN** it throws `InvalidOperationException`

#### Scenario: A replay that leaves a layer open

- **WHEN** a layer's recorded commands are replayed into a builder without their `EndLayer`
- **THEN** `Build` throws `InvalidOperationException`

### Requirement: A recycled frame fills the region lists of the frame before last

A host that recycles its frames SHALL hand the frame before last to the next frame, which SHALL empty that frame's region lists and fill them rather than allocate its own. The frame input reads until the next one is drawn SHALL keep its lists untouched, and a host that keeps its frames SHALL share no list between two of them.

#### Scenario: Four frames

- **WHEN** a recycling host draws four frames of a page with twelve buttons
- **THEN** the third frame's hit regions are the first frame's list and the fourth's are the second's, never the frame just before, and each holds twelve regions

#### Scenario: A press many frames in

- **WHEN** a recycling host draws thirty frames, each after a press on one of six buttons
- **THEN** each press runs the button it landed on, five on each

#### Scenario: A pressed frame

- **WHEN** the perf harness reads a steady frame after a press on the stateful dashboard
- **THEN** it allocates under 31 KiB, and a frame that rebuilds every card does not

### Requirement: A layer nothing of which reaches the surface takes no target

A renderer SHALL draw nothing of a layer scope when nothing the scope holds can reach a pixel of the surface: it SHALL
take no target or surface for it, nor for the layers inside it, and SHALL composite nothing of it. What a command can
reach SHALL be read conservatively from the command as recorded: its shape's bounds under its transform, widened by
its stroke's half, its shadow's blur and its edge's anti-aliasing (half a pixel at the transform's
average scale, and one device pixel), and cut by its clip; a masked layer SHALL reach no further
than its own rect. A layer part of which can reach the surface SHALL composite as before, and no pixel of any frame
SHALL change.

#### Scenario: A layer below the fold

- **WHEN** a window draws a frame whose group layer, masked layer, clipped-away layer or layer moved off by its
  transform lies entirely past its edge
- **THEN** the frame takes no target and runs no pass but the window's own

#### Scenario: A layer across the edge

- **WHEN** a layer lies past the edge but for its stroke, its shadow's blur, part of its last column or what its
  rotation brings in
- **THEN** it takes its target and composites as before

#### Scenario: The picture does not change

- **WHEN** the golden scene of layers across and past the edge is drawn by the Reference, Metal and Vulkan
- **THEN** each matches the golden that was drawn with no layer skipped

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

### Requirement: A draw shades only the pixels its command can reach

The shared renderer SHALL hand every draw it encodes for a display-list command the device pixels that command can
paint, and a GPU command list SHALL shade no pixel outside them. That rectangle SHALL be at least the one
`DisplayList` reads for its layers: the command's shape under its transform, widened by its stroke's half, its
shadow's blur and its edge's anti-aliasing, and cut by its clip. It SHALL be rounded outward to whole pixels and cut
to the surface. A command that reaches no pixel of the surface SHALL NOT be drawn, a command whose reach is not a
number SHALL be drawn over the whole surface, and the Reference backend SHALL be unchanged. Bounding a draw SHALL move
no pixel: the goldens SHALL be byte for byte what they were.

#### Scenario: A small fill on a large surface

- **WHEN** a fill of a 4 by 4 square at (8, 8) is drawn on a surface of 2560 by 1600
- **THEN** the draw carries a scissor that contains that square and is no larger than 8 pixels on a side, not the
  surface

#### Scenario: A command wholly outside the surface

- **WHEN** a fill whose rectangle lies below a surface's last row is drawn
- **THEN** the renderer asks the device for no draw of it

#### Scenario: A command that reaches everything stays whole

- **WHEN** a fill of the whole surface, and a fill whose clip has an edge that is not a number, are drawn
- **THEN** each draw carries a scissor that is the whole surface

#### Scenario: A shadow's blur is inside its scissor

- **WHEN** a shadow of blur 16 under a box is drawn
- **THEN** its scissor contains the box widened by the blur on every side, cut to the surface

#### Scenario: A frame on a GPU backend

- **WHEN** the goldens are drawn on Metal and on Vulkan
- **THEN** every pixel is what it was before the draws were bounded

#### Scenario: What the bound costs a surface

- **WHEN** a thousand fills of a 4 by 4 square are drawn on 2560 by 1600 and on 640 by 400
- **THEN** the larger takes about what the smaller takes, on Metal and on Vulkan

### Requirement: An open layer costs a frame what it adds

What the host says of the person's input for a frame (the press it holds, the focus, the pointer, the field under edit with its caret, its selection and its composition, the density and the window) SHALL be held once for the frame and read by every layer of it. A layer SHALL hold of its own only what its walk pushes and restores, so nothing one layer leaves there reaches the next.

#### Scenario: Eight more layers

- **WHEN** the perf harness reads a steady frame of the dense scene with 24 layers open, and one with 32
- **THEN** each of the eight adds less than 352 bytes, and one that carries its own copy of the frame's input does not

#### Scenario: The input on one of three buttons

- **WHEN** a page and two layers over it each hold a button, and the pointer, a press and then the focus are on one of them
- **THEN** that button alone is drawn hovered, pressed and then focused, whichever of the three it is
