- **2026-12-06 · A block dragged freely over a grid lands where it is dropped, by pointer, touch and keyboard, on the
  web and on Photon**: a User Story under #1534 ([#2117](https://github.com/eQuantic/equantic-ui/issues/2117)), in three
  slices ([#2118](https://github.com/eQuantic/equantic-ui/issues/2118),
  [#2119](https://github.com/eQuantic/equantic-ui/issues/2119), [#2120](https://github.com/eQuantic/equantic-ui/issues/2120)).
  A scheduler's week could not move an event to another time and another day in C#: `Draggable` follows one axis,
  `Sortable` places by index and `DropTarget` takes files. `DropZone` and `DragItem` now say it: a zone reports a
  `ZoneDrop`, the item, the zone it left, the zone it lands in and the place of the block's top-start corner in the
  zone's coordinates, snapped to the zone's `Step` and kept inside it, with the pointer beside it; its guard is asked
  first and its hover is reported once a step. A mouse picks a block up past 5 px and a finger after a hold, so a tap
  still opens it; the keyboard carries it by the steps and across to the next zone of its group, each step said in the
  app's words (`Describes`). Photon carries it the same way, by one arithmetic both targets run (`ZonePlacement`), and
  the console's `/week` and the Photon studio's Week section move their events. On the web a carried item, a sortable
  list's too, now stays dimmed while the app builds again at each place it is told of: the build had been writing the
  dimming away at the first report since #1535. And a keyboard carry dropped by Enter or put back leaves the next Space
  to its button, a sortable list's carry too: it had been holding off the next Space's release anywhere on the page since
  #1536. Proposed and archived through OpenSpec (`openspec/specs/drop-zones`).
