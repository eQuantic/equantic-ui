# Proposal

Closes #3296, a sub-issue of #3142. A hover pictured inside a disabled control shows nowhere.

## Why

`interaction-states` says that no box inside a disabled control applies a state, real or pictured, on either target. A `Simulated` around the control is masked where the walk enters it. One inside it is not, and its hover reached the box in three places: on Photon at rest, where the web already left it out, and on the web under a header's `Scrolled` and `Collapsed` looks, in the server's lowering and in the browser's.

## Prior art

Flutter decides it the same way: a disabled `InkWell` takes no hover, since `handleMouseEnter` asks `enabled` first, and drops the highlight it had when it is disabled (`packages/flutter/lib/src/material/ink_well.dart`, read 2026-12-29). Blazor and MAUI have no pictured state.

## What Changes

- The hover is guarded by the disabled control where the focus and the press already are, on Photon and in both web lowerings.
- The spec gains the scenario of a picture inside the control.
- `control-states.spec.ts` reads a glide that lasts a minute, so a loaded machine meets it still gliding.

## Capabilities

### Modified Capabilities

- `interaction-states`: the requirement stands, with the scenario it lacked.

## Impact

- **Public surface:** none.
- **Behaviour:** a gallery that pictures a hover inside a disabled control sees its resting look, as it does for a focus and a press.
