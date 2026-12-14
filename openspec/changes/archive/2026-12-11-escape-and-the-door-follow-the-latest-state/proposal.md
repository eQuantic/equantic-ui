# Proposal

Closes #2215 and #2216, Bugs under #2069, found by the secondary review of #2205 and fixed in it.

## Why

- **#2215.** An `Anchored` panel with `motion` stays mounted while closed, so its transitions have an element to glide, and it declared Escape whether it was open or not. A closed motion panel therefore held an Escape binding. Pressing Escape called its `onDismiss` while it was closed. Since the dispatcher runs the last declared match, it also took Escape from an open panel earlier in the tree, which then did not close. Photon registers the binding only while the panel is open.
- **#2216.** After each render of a code or sheet surface, `readAfterRender` hands the assistive door the surface's text and caret, through two frames and a 48 ms timeout, and nothing invalidated an earlier render's reads. Two renders within 48 ms, on consecutive keystrokes, let the older render's timeout write its stale reading back over the newer one. A screen reader saw the text and the caret jump backwards for up to 36 ms.

## What Changes

- `lowerAnchored` declares Escape only while `node.open === true`. The closed panel and scrim are still lowered as before, so the DOM does not change.
- `readAfterRender` keeps a generation per model and per door, and a frame or a timeout of an earlier render returns without writing. It is per door as well, since an adaptive layout mounts every arm, and two doors of one model would otherwise skip each other's reads.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `anchored-panels`: an anchored panel holds Escape only while it is open.
- `screen-reader-parity`: only the latest render's reading reaches a surface's door.

## Impact

- `src/eQuantic.UI.Runtime/src/shared/lowering/containers.ts`, `src/eQuantic.UI.Runtime/src/shared/lowering/text-door.ts`
- `src/eQuantic.UI.Runtime/src/shared/anchored.spec.ts`, `src/eQuantic.UI.Runtime/src/shared/code-editor.spec.ts`
