## Why

Closes #2117 and its three slices (#2118 the web by pointer and touch, #2119 the keyboard and the reader, #2120
Photon), a user story of #1534 (sortable lists and drag and drop across containers).

A scheduler's week is an hours grid: one column a day, one row every half hour, each event a block placed by its day
and time in a `Stack` with `Positioned`. Moving an event means dragging its block to another place on the grid, to
another time of the same day or to another day. None of the SDK's drag nodes can say that: `Draggable` follows the
pointer along one axis, `Sortable` moves items between lists by index, and `DropTarget` takes files only. **Nothing in
the vocabulary can say "this block is carried over this area, and lands where it is dropped".**

## What Changes

- **Vocabulary** (`eQuantic.UI.Primitives`), all added:
  - `DropZone(child, id, onDropped, announcements)`: an area items are carried over, a week's grid or one day's
    column. Zones of one `Group` take each other's items. A place is the carried item's top-start corner in the
    zone's own coordinates, from its top and its reading start, snapped to the zone's `Step` (a `Size`, across and
    down, 0 on an axis without one) and kept inside the zone. `OnHovered` reports the place each time it changes,
    `Accepts` is the app's guard, asked before a place is offered, and `Describes` gives the app's words for a place,
    which a reader hears. `Label` names the zone to a reader.
  - `DragItem(child, id)`: a block a pointer or the keyboard picks up, with `Name` for the steps said and `Enabled`.
  - `ZoneDrop(Item, From, To, Position)` with `Pointer`: the place, and the pointer in the same coordinates,
    unsnapped, which a zone of several columns reads the column under the finger by.
  - `ZoneAnnouncements(Instructions, PickedUp, Moved, Refused, Dropped, PutBack)`: the words each step is said in,
    `{0}` the item's name and `{1}` the place.
  - `ZonePlacement`, the arithmetic both targets run: the snap, the edge, a key's step and the zone a key takes an
    item to.
- **Components**: `UI.DropZone` and `UI.DragItem`, the SDK's words in the reader's culture (English, Spanish,
  Brazilian and European Portuguese) when the app gives none.
- **Web realizer**: the client does the physics, with the gesture core and the copy a sortable item uses. A mouse
  picks a block up past 5 px and a finger after holding it still for 250 ms, so a tap still opens a block that is a
  link and a swipe still scrolls; a copy follows the pointer, the block is dimmed, the scroller under the pointer
  scrolls near its edge, Escape puts it back, and the click a carry ends in is swallowed. The keyboard picks a block
  up with Space, moves it by the steps with the arrows (across, to the next zone of the group when the axis has no
  step or the step would leave the zone), drops it with Enter or Space, and Escape or Tab puts it back, each step said
  through the polite live region a sortable's steps use.
- **Photon**: the host does the same, with the copy and the dimming a sortable item has, and the same keys and
  words.
- **A carried item stays dimmed on the web**, a sortable list's too: the app builds again at each place it is told of,
  and that build wrote the item's element without the dimming, from the first report on, since #1535. The dimming is
  kept until the carry ends (`keepDimmed`, shared by both controllers).
- **The next Space after a keyboard carry presses its button on the web**, after a sortable list's carry too: a carry
  dropped by Enter or put back went on holding off the next Space's release anywhere on the page, since #1536, so a
  button pressed with Space did nothing once. The release is held off only for the Spaces the carry took
  (`holdSpaceRelease`, shared by both controllers).
- **Samples**: the dashboard and the Photon studio gain a week whose events move by pointer, touch and keyboard.

What a developer writes, a week of one zone a day:

```csharp
DropZone(
    Stack(children: [.. day.Events.Select(e => Positioned(DragItem(EventCard(e), e.Id), top: e.Top, start: 0))]),
    id: day.Id,
    onDropped: drop => SetState(() => Week.Move(drop.Item, drop.To, Week.TimeAt(drop.Position.Y))),
    group: "week",
    step: new Size(0, HalfHour),
    onHovered: drop => SetState(() => _landing = drop),
    accepts: drop => !Week.IsClosed(drop.To),
    describes: drop => $"{Week.DayName(drop.To)}, {Week.TimeAt(drop.Position.Y):HH:mm}")
```

## Capabilities

### New Capabilities

- `drop-zones`: what a `DropZone` reports while a `DragItem` is carried over it and when it is dropped, the snap to
  the steps, the guard, the pointer's and the finger's activation, the keyboard and what a reader hears, on the web and
  on Photon.

### Modified Capabilities

None.

## Impact

- **Vocabulary**: `Nodes/DropZone.cs`, `Nodes/DragItem.cs`, `Nodes/ZoneDrop.cs`, `Nodes/ZoneAnnouncements.cs`,
  `Sorting/ZonePlacement.cs`, `IVisualNodeVisitor` (two visits), `Elements/ChildSlots.cs`. The public surface grows,
  additions only, in the change's own `PublicAPI.Unshipped` files.
- **Components**: `UI.cs` (two factories), `SdkStrings.Zones`, six strings in each `SdkResources` culture.
- **Web realizer and its TypeScript twin**: `WebLoweringVisitor.Zones.cs`, `lowering.ts`, `nodes.ts`,
  `vocabulary.ts`, `value-types.ts`, `node-kinds.generated.ts`, the transpiled `ZonePlacement` and `SdkStrings`, a new
  `dom/drop-zone.ts` controller; `dom/sortable.ts` shares its copy, its look, its scroller and its live region. The
  served runtime grows, by its own delta.
- **Photon**: `EmitVisitor.Zones.cs`, `PhotonHost.Zones.cs`, `MeasureVisitor`, `SemanticsVisitor`.
- **Email realizer**: walks into the child, an area drawn as it stands.
- **eqc, SDKs, templates, `appsettings`**: nothing.
- **Docs**: the wiki's Components page in every language, a row in `docs/FLUTTER-PARITY.md`, a ledger entry.

No break. Rules of `docs/PRINCIPLES.md` followed: 2 (a scheduler is an app's, the Francine Bolos back office's week
among them), 4 (written once, realized by the web and by Photon in the same change), 5 (`DropZone` and `DragItem`
name what a person does, in no target's words), 6 (Flutter's `Draggable<T>` and `DragTarget<T>` answered first, see
the design), 14.
