## Context

- `Sortable` and `SortableItem` (#1535) put items in order by drag and by keyboard on the web and on Photon: the
  lowering marks the child with `data-eq-sort*` attributes and handlers for `eq-sort-*` custom events, the runtime's
  `dom/sortable.ts` runs the gesture on the gesture core (`dom/pointer-gesture.ts`) and dispatches the events, and the
  handlers call the C# callbacks; `PhotonHost.Sorting` does the same on Photon. A place is an index.
- `Draggable` follows one axis, and `DropTarget` takes files from the system.
- Flutter has `Draggable<T>` (`data`, `feedback`, `childWhenDragging`) and `DragTarget<T>` (`onWillAcceptWithDetails`,
  `onAcceptWithDetails`, `onMove`, `onLeave`), whose `DragTargetDetails` carries the data and the global offset of the
  feedback.

## How Flutter solves it

`Draggable<T>` carries a value, `DragTarget<T>` asks whether it will take it and is told where its feedback stands, in
global coordinates, which the app turns into its own. A calendar package then snaps that to its slots itself. What this
change keeps: the item carries the app's own id, the zone is asked before a place is offered (`onWillAccept`), told
each move (`onMove`) and when the item leaves (`onLeave`), and the drop is the app's to apply. Where it goes further: the
place arrives in the zone's own coordinates, from its reading start, already snapped to the app's steps and kept
inside the zone, so the app reads a time and a day rather than converting a global offset, and the same steps drive
the keyboard, which Flutter leaves to each app. `docs/FLUTTER-PARITY.md`'s row for `Draggable` and `DragTarget` says
so.

The names: `Draggable` already names a surface that follows one axis and `DropTarget` an area files land on, so the
pair is `DragItem`, what is carried, and `DropZone`, where it lands, words of what a person does in no target's
language.

## Decisions

### 1. Two nodes and two records, keyed by strings, as a sortable's

`DropZone` marks an area and `DragItem` a block, which belongs to the nearest zone above it and is carried to the
zones of that zone's group; an empty group is the zone alone, as a sortable's is. Both are layout-transparent: the
grid's `Stack` and its `Positioned`s stay the author's.

### 2. The place is the carried block's corner, snapped to the zone's steps

A block picked up by its middle should land with its top where its top was carried, not where the finger is, so its
event starts at the snapped time: the place is the block's top-start corner, from the zone's top and reading start.
The pointer travels in the record too, unsnapped, for a zone of several columns that picks a column by the finger.
The zone's `Step` snaps the place on each axis that has one, and a report is made each time the snapped place
changes, so a hover builds the component once a half hour rather than once a pixel. The place is kept inside the zone,
on the last step that fits.

### 3. A place is measured in the zone's own box

The scroller goes around the zone, as a week's grid sits inside a vertical scroller: the zone's box moves with the
scroll, and the place inside it does not. A zone that scrolls itself would need its content's offset, which neither
target reads the same way; it is not offered.

### 4. The keyboard moves by the same steps, and across to the next zone

The arrows move the block one step along an axis that has one, and on an axis without one, or where the step would
leave the zone, to the nearest zone of the group that way, the corner kept and snapped there: a week of one zone a day
steps its half hours with the vertical arrows and its days with the horizontal ones. A place the guard refuses is
passed over, as a pointer passes over a closed day. Enter drops the block (Space too, as a sortable's), and Escape,
Tab and a press put it back.

### 5. A reader hears each step in the app's words

A place has no position and count to say, as a list's has: what a reader needs is the day and the time, which only the
app knows. `Describes` gives the app's words for a place, and `ZoneAnnouncements` frames them, the SDK's in the
reader's culture unless the app gives its own; without `Describes`, the place is the zone's label.

### 6. The pointer's physics and the look are a sortable item's

The gesture core, the 5 px and 250 ms thresholds, the copy, its lean, its shadow, the dimming, the edge scroll and the
live region are the ones a sortable item uses, shared rather than copied: on the web `dom/sortable.ts` exports them,
and on Photon a carried block keeps a `SortLiftState`, which the paint walk already dims and copies.

## Risks / Trade-offs

- [A zone with no step reports every pixel] → it is opt-in, as `OnHovered` is, and a zone with steps reports once a
  step.
- [A zone that scrolls itself measures its places in its viewport] → documented, and the scroller goes around it.

## Migration Plan

Nothing to migrate: every member is added.

## Open Questions

None for this change.
