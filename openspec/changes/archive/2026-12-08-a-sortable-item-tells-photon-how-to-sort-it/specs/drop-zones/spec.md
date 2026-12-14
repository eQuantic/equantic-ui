## ADDED Requirements

### Requirement: On Photon a block's stops say how to carry it

On Photon every keyboard stop inside an enabled `DragItem` of an enabled `DropZone`, the stop of a `Pressable`, a `Link`
or an `Adjustable`, SHALL be described by the `Instructions` of the nearest zone's `Announcements`, after the words that
describe it already, as the web appends them to the focused control's `aria-describedby`. A text field inside a block
SHALL take none, and neither SHALL a block outside every zone, a disabled block, a block of a zone that is off, or a
block of a zone with no words. The zone's words SHALL describe nothing past the zone.

#### Scenario: The SDK's instructions on a block

- **WHEN** a zone built with the SDK's words holds a block whose child is a pressable named `a`
- **THEN** the semantics tree's node for `a` is described as "Press Space to pick it up, the arrow keys to move it, and
  Enter to drop it."

#### Scenario: Nothing more where nothing carries

- **WHEN** a pressable stands in a block outside every zone, in a disabled block, in a block of a zone that is off, or
  after the zone
- **THEN** its node is not described
