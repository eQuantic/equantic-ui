# Proposal

Closes #2834 and #2832, two Bugs of a `DropZone`.

## Why

- **An item landed on what it could not be seen over.** With a dialog, a bar or another block over a zone, an item let go
  there was dropped into the zone behind it: the zone was found by its box alone, whatever stood in front. A press at the
  same point reaches what is in front, and so does a drop everywhere else a person drags something. The sortable list and,
  on Photon, the target for files found their place the same way (#2834).
- **A zone stopped asking at its edge.** `Accepts` is asked and `OnHovered` reported once per place, and a place was told
  from the next by the corner kept inside the zone. A block held at the zone's edge goes on being carried, and its pointer
  with it, while the kept corner stands still: a week in one zone, whose app reads the day by `Pointer`, was asked once
  about the last day, or not at all, and the outline stayed on the day before (#2832).

## What Changes

- **What takes a carried item is what a press there would reach**, for a drop zone and a sortable list on both targets, and
  for a target for files on Photon, where a browser sends the files to what is in front by itself. What stands over a
  holder and draws or answers at the point keeps the drop from it. What the holder itself holds does not, nor does a box
  that paints nothing, nor the carried item where it stood.
- **Each step a pointer carries an item past the zone's edge is a place of its own**: the guard is asked and the hover
  reported again, with `Position` kept where it was and `Pointer` where it went.
- **The copy that follows the pointer takes no part in what is under it** in a browser, whatever it holds.

**Breaking, for an app that counted on it**: a sign an app paints over a zone or a list from OUTSIDE it, at the pointer,
now covers it, so nothing is offered there. It is painted inside the holder, where every sample and the wiki paint it.

## Impact

- `PhotonHost.Sorting`, `.Zones`, `.Drop` and `.Listeners`, `PointerTarget`, `dom/carry.ts`, `dom/drop-zone.ts`,
  `dom/sortable.ts`, and `dom/solid.ts`, which the listeners' hit test and a carry now share.
- `ZonePlacement.Carried`, public because its twin is what the browser runs. An app has no need of it.
- `openspec/specs/drop-zones`, `openspec/specs/sortable-lists`, `openspec/specs/file-picking`
