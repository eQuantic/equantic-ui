# Proposal

Closes #2123, a Bug under #2069, found by `tests/e2e/tests/focus.spec.ts` (#1897).

## Why

A drop zone reports every place its keyboard's carry reaches, and an app may build the carried item again there: the
dashboard's week draws where the item would land, before the items of the day, so every report put each item one place
further along. The element that held the keyboard was replaced, and the focus fell to the page as soon as the carry
started; after Tab put the item back, the next Tab began from the top of the page. The dropped item already took the
keyboard back after Enter, two animation frames later.

Photon knows an element by its place, so the same week moved its focus off the carried item too: it fell after Space,
and after Escape it stood on the item that took the carried one's place. Its Tab also moved through the frame the cancel
had not rebuilt yet, so the focus left with the place it landed on.

## What Changes

- The carried item keeps the keyboard while it is carried, and once Escape puts it back, however the app builds it again
  at the places the zone reports. On the web it is followed after the write each report asks for, as a focus node's
  request is applied after the write that follows it (#2392), and only when the focus fell to the page; the dropped item
  is followed after that same write rather than two frames later. On Photon the frame after each key gives the focus
  back to the item when it is not inside it.
- Tab puts the item back and moves the focus on from it, to the stop after it, as it does when nothing is carried. The
  browser's Tab moves after the write the cancel asked for; Photon's moves once the frame the cancel left is built.

For a developer: nothing to write. A key in a carry no longer loses the focus to the way the app builds the item.

## Parts reached

- The runtime: `dom/carry.ts` and `dom/drop-zone.ts`. The native track: `PhotonHost.Zones.cs`. No public or developer
  surface moves.
