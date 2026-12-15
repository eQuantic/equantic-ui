# Proposal

Closes #2427, a Bug under #2069, found in the third review round of #2399.

## Why

Photon follows one press at a time (`TheOnePointer`): the listeners a press went down on hear its moves until its up or
its cancel. `PhotonHost.HearDown` started by forgetting the press it was following, so a press that went down while
another was still followed left the earlier listeners in the state their down put them in, with no up and no cancel. A
listener that keeps state between its down and its up (a dial being turned, a pressed highlight) stayed in it.

The gesture router already does the right thing for its recognizers: a pointer that goes down while its arena is still
open is ended as cancelled first (`GestureRouter.Down`). The listeners did not follow it.

## What Changes

- A press that goes down while another is followed first cancels the followed one, telling its listeners
  `PointerPhase.Cancel` where it was last, then is heard as a new press. A down that lands outside every listener still
  cancels the followed press.

For a developer: nothing to write. A listener that saw a down always hears its end.

## Parts reached

- The native track: `PhotonHost.Listeners.cs`. No public or developer surface moves.

## Out of scope

Whether Photon should follow more than one pointer at a time, as Flutter's `GestureBinding` keeps one hit test per
pointer and the web follows each `pointerId`, is a decision of its own. Today's shells keep a second finger from
reaching the host (iOS tracks one touch, Android handles only the first finger's down), and another mouse button asks for
the context menu, which keeps a followed press followed.

## Principles

- PROVING: the cases drive two downs with no up between them through `PhotonHost`, and fail with main's `HearDown`.
