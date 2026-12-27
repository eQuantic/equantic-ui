## ADDED Requirements

### Requirement: A glide starts from its own first frame

On Photon the first frame of a glide from rest SHALL be its beginning: it draws the scroll view where it stands, and each
frame after it moves the view by the time since the frame before. How long the window rested before the wheel, the key or
the fling that started the glide SHALL change nothing in how it moves, and a glide asked for while another still moves the
view SHALL go on from the frame before.

#### Scenario: A wheel's notch after a pause

- **WHEN** a window has drawn nothing for an hour, and a wheel's notch of 200 dp reaches a scroll view whose frames are then drawn 16 ms apart
- **THEN** the first six frames draw the offsets that they draw when the notch comes with no pause, and no two of them are the same

#### Scenario: A glide after one that landed

- **WHEN** a glide has landed, five seconds pass with no frame, and a second notch reaches the scroll view
- **THEN** the first frame draws the view where the first glide left it, and the second one moves it by one frame's part of the glide
