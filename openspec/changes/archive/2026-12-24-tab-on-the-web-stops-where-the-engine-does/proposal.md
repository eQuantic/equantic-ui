# Proposal

Closes #2823, a Bug under #2736.

## Why

A page that builds a `Focus`, a `FocusScope` or an `Overlay` has its Tab moved by the one focus manager, which must stop
where the browser's own Tab does. It did not in four cases, each measured over plain markup with no runtime on the page:

- **In Firefox**, a box that scrolls is a stop whatever it holds, so the arrow keys scroll it. The walk knew Chromium's
  rule alone and went past the content of 21 of the dashboard's screens: with the keyboard alone, a person scrolled them
  only once a control inside had the focus.
- **In Chromium**, a box that scrolls is a stop when Tab stops at nothing inside it. The walk also left out a box holding
  a control Tab passes by, one with `tabindex="-1"`, and stopped at the outer of two boxes one inside the other.
- **In both**, a frame behind a control the walk skips was given the focus by a script. The browser goes on in a frame
  focused that way from where a press last left it, so Tab went past the frame's first controls, and Chromium stopped at
  the frame's page first.
- **In Chromium**, a control the walk skips, alone in a box that scrolls, is held out of the browser's Tab at the page's
  edge. That makes the box a stop, so Tab landed on it in place of leaving the page.

The issue first said that the walk loses the first control of a frame in Firefox. That is Firefox's own answer to a second
walk over the same frame, with or without the runtime, and it was the test that walked one frame four times.

## What Changes

- **The stops at a scroller are the engine's own**: Firefox's rule in Firefox, and Chromium's, corrected, elsewhere.
- **The browser takes the focus into a frame whenever it stands ahead**, with what the walk passes over on the way held
  out of that one Tab, as it already is at the page's edge. A box left with no stop goes with the control it held.
- **The focus cases of the browser suite run in Firefox too**, every screen of the dashboard among them, so the next
  difference fails there.

An app changes nothing.

## Impact

- The runtime: `dom/focusables.ts` and `dom/focus-manager.ts`. No public API and no setting moves. Photon has its own
  tree order and no frame, and does not change.
- `tests/e2e`: `focus.spec.ts` in the Firefox project, where the walk back starts at the page's end, since Firefox holds
  the focus at the page's edge.
- `openspec/specs/focus-traversal`
- `docs/PRINCIPLES.md`: the browser is asked, never assumed. Which engine runs the page is the one thing assumed here,
  since no script can ask a browser where its Tab stops.
