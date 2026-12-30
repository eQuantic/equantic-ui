# Proposal

Closes #3275, a Bug under #3142.

## Why

A component that declares no constructor lost, in the browser, everything its caller assigned to it. `new Step { GlobalKey = _step }`
and `Step(key: "a")` cross as `new Step({ … })`, the configuration object a twin's constructor applies last, and this twin was
written with no constructor: JavaScript's own handed the object up to the runtime's root component, which assigned it, and the
classes below that one then started their fields over it, the key at null among them. Nothing said so. A list of such components
matched its items by position, so the state of one moved to another when the list changed order, a `GlobalKey` kept nothing, and
a bookmark was no target for a link, on a page the server had drawn right.

The emitter wrote the constructor where there were parameters to take, members to start or a body to run. What it left out is
the third thing a constructor of a twin is for: taking what the caller assigns.

## What Changes

- **The twin of a component that can be constructed always has a constructor that takes the configuration object**, whatever the
  component declares. An abstract one with nothing of its own still has none, since no caller constructs it.

Reaches eqc alone. No public surface and no developer surface moves. A component that had no constructor grows by one line.
