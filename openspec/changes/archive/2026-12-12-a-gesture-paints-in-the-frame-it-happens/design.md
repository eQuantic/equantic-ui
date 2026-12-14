# Design

## Context

`scheduleRenderFlush` (`src/eQuantic.UI.Runtime/src/core/render-scheduler.ts`) is the one place the browser's three
render owners (a `StatelessComponent` page, a `StatefulComponent` page, the `LayoutHost` above them) ask for a render.
It raced `requestAnimationFrame` against a 100 ms timer, so a click's render ran in the next frame's callbacks. The
harness's gesture script waits for the DOM to satisfy a test (a `MutationObserver`) and then for a frame and a task; an
observer's frame requested from inside the frame's callbacks is the next frame, which is the one frame the issue
measured.

## How Flutter does it

`setState` calls `markNeedsBuild`, which puts the element on the `BuildOwner`'s dirty list and asks the engine for a
frame (`scheduleFrame`). The frame's build phase (`buildScope`) builds every dirty element, then layout and paint run,
all in the frame the mark was made for. A mark made during the build phase of an element already built is kept for the
next frame (the engine's `BuildOwner` here keeps it in `_dirtyNextFrame` for the same reason). Blazor Server and Blazor
WebAssembly render inside the event's own task.

On the web the frame the event's mark is made for is the one that follows the event's task: the browser runs the task,
then its microtask checkpoint, then (when a frame is due) the frame's callbacks, style, layout and paint. A render at the
microtask checkpoint is therefore Flutter's build phase of that frame: after every handler of the event has marked what
it marks, before anything is laid out.

## Decisions

1. **The render runs at the end of the asking task (`queueMicrotask`).** Several `SetState` calls in one handler, and in
   the handlers one event reaches (a click that dispatches another), are coalesced by each owner's own
   "already scheduled" flag, as before. A microtask runs in a hidden tab too, so the background-tab freeze the frame path
   guards against cannot happen on this path.
2. **A render asked for while a render runs waits for the frame.** The scheduler counts the renders it is running; a
   request made inside one (a `SetState` in a build, the `BuildOwner`'s next-frame list at `EndFrame`) takes the frame
   path. Without it a build that asks for itself would loop in microtasks, where no frame and no input can interrupt it.
3. **A task runs at most eight renders before the next waits for the frame.** What runs after the write (a layout
   builder that measures its box and marks its component) asks for a render outside any render. A chain of these is
   legitimate (the write, the measure, the build for the measured size) and short; a chain that never settles is a
   loop, and the bound hands it to frames, which pace it as they always did. The count restarts with the next task (a
   0 ms timer).
4. **The frame path keeps everything it had.** `requestAnimationFrame` raced against the 100 ms backstop, skipped when
   the document is hidden, and drained on `visibilitychange`.
5. **The atomizer memo is per theme's variable map.** `atomizeEntries` rewrote, hashed and ensured each declaration on
   every render; the class of a property and value is fixed for a theme, so it is kept in a map under the theme's
   variable map (a `WeakMap`), and the test hook that forgets the registry forgets it too. Only a declaration whose rule
   was ensured enters it.

## What was measured and left

The profile of the sort, the inline edit and the route change shows the grid page lowered whole by each of them (about
50 ms of lowering for 1,000 rows on an M4 Pro, unthrottled), where a sort reorders rows and an edit changes one cell.
Lowering only what changed is the structural fix and is out of this change's reach; it is filed under #2194 with the
profile.
