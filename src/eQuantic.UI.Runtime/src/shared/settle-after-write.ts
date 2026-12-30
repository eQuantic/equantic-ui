/**
 * What is owed to the nodes a tree holds once that tree is WRITTEN: the focus a dialog takes, the room a layout builder
 * is told, the picture a filling canvas draws. A node declares it as it lowers, and it can only be done against the
 * document, so whoever writes a tree asks for it here, and it runs in the microtask after the write.
 *
 * Two write one: the end of a page's render (`exitPass`), and an animated builder's own frame, which writes with no
 * render. The frame asked for none of it, and a canvas in one was never painted again, a dialog that opened in one took
 * no focus, and a layout builder drew nothing until the page next rendered (#2751).
 *
 * Asking is cheap: each registry answers at once when nothing was declared, and what looks at the whole document (the
 * traps, the open panels, the pinned chrome) reads an attribute's elements and writes only what changed.
 */

import { renderPending } from '../core/render-scheduler';
import { commitAnchoredPanels } from '../dom/anchor-panels';
import { scheduleCutBoxReturn } from '../dom/cut-boxes';
import { followScrolls, giveScrollsBack } from '../dom/kept-scroll';
import { commitFocus } from '../dom/focus-commit';
import { installFocusRing } from '../dom/focus-ring';
import { installHoverRevealSuppression } from '../dom/hover-reveal';
import { afterWrite } from './after-write';
import { scheduleInViewCommit } from './in-view';
import { schedulePinnedLayers } from './pinned-layers';
import { scheduleScrollViewportCommit } from './scroll-viewports';
import { scheduleScrolledSync } from './scrolled-pinned';
import { scheduleAnchorOffset } from './sticky-offset';
import { settleSurfaces } from './surfaces';

/** The anchored panels are placed last of what the write sets off: a scroll view given an offset, a table view that moves its
 * cells' layer and a custom layout each move the anchor in a turn of their own, and all of theirs were asked for by then. */
const placeAnchoredPanels = (): void => afterWrite(commitAnchoredPanels);

/**
 * The focus after a frame's own write. A request made with a `setState` waits for the write of the render it asked for
 * (#1897), and a frame can come first, as when a run's end asks for both: applied then, the focus went to the control
 * that render replaces, and was lost with it. That render's own settling applies it.
 */
const commitFocusOfAFrame = (): void => {
  if (!renderPending()) commitFocus();
};

/** Asks for what the tree about to be written owes, in the microtask after the write: a render's, or a frame's own. */
export function settleAfterWrite(writer: 'render' | 'frame'): void {
  // What the write moved is scrolled back to where it stood first of all (#2853): the focus may scroll to its control
  // after, and a scroll view goes where the pass asks it to.
  afterWrite(giveScrollsBack);
  // Before what moves the focus, whose control is measured as the focus reaches it (#2807), and after the write, which can
  // have taken what was measured of the control that has it.
  afterWrite(installFocusRing);
  // The focus is settled against the DOM the pass produced once it is written: a modal layer that appeared takes it and
  // one that vanished gives it back (§10, #1899), and a node's request lands after them, so a control the same state
  // change removed is gone before the focus moves, and a node first shown by the pass is attached (#1897).
  afterWrite(writer === 'render' ? commitFocus : commitFocusOfAFrame);
  installHoverRevealSuppression();
  scheduleCutBoxReturn();
  followScrolls();
  // An anchored panel goes where it has room once the pass is written and its box can be measured (#1933, #2696), as
  // Photon's realizer puts it once its layer is laid out.
  afterWrite(placeAnchoredPanels);
  // Scroll views measure their viewport (and adopt an initial offset) once the pass is WRITTEN —
  // a windowed list is (offset, viewport), and neither is knowable before the pass has mounted.
  // Measured here, it was the tree before this one (see scroll-viewports.ts).
  scheduleScrollViewportCommit();
  // The surfaces only some pages draw (a table's window, a canvas that fills, a builder's room) settle there too, each by
  // the module its node brings: this one names none of them, or every page would download them all (#2341).
  settleSurfaces();
  // An element cannot be observed before it exists — and at THIS moment it still does not. The
  // pass produced a tree; the render manager writes it once the pass has returned. So the commit
  // waits for the microtask after the write (see scheduleInViewCommit).
  scheduleInViewCommit();
  // Republished per pass, and DEFERRED for the same reason the in-view commit above is: the chrome
  // is not in the document until the render manager writes this pass's tree, so measuring here
  // would find nothing on a client-only render. Costs a write only when the number moved.
  scheduleAnchorOffset();
  // A pinned header mounted this pass is set from its surface once the pass is WRITTEN, so one on a
  // page that is already scrolled is scrolled from its first frame (#506).
  scheduleScrolledSync();
  // And each pinned header takes its layer among the others: one inside a section is under the one the
  // section scrolls under (#2337).
  schedulePinnedLayers();
}
