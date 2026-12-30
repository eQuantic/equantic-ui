/**
 * The lowering of an overlay, the viewport layer above the page (C# twin: `WebLoweringVisitor.Containers.cs`,
 * `LowerOverlay`). It brings the focus manager's driver, which takes the focus into a modal layer and gives it back
 * (#1899), so a page that builds one has the driver before its first layer opens.
 */

import type { HtmlNode } from '../../core/types';
import '../../dom/focus-manager';
import { boundaryLowered, containerLowered } from '../naming-parts';
import type { OverlayNode } from '../nodes';
import { appendDeclarations } from './containers';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { motionTransition } from './styles';
import { lowerNode, showLayer } from './walk';

/** Phase C mirror: the generated fixed inset-0 stacking layer (.eq-overlay). */
export function lowerOverlay(node: OverlayNode, context: LoweringContext, path: string): HtmlNode {
  const layer: HtmlNode = {
    tag: 'div',
    attributes: {
      class: node.modal === false ? 'eq-overlay eq-overlay-passthrough' : 'eq-overlay',
    },
    events: {},
    children: [],
  };
  // §10 dialog semantics + the trap marker (C# twin: LowerOverlay). A modal layer that is OPEN is
  // a dialog: aria-modal is what tells assistive tech the page behind is inert, tabindex=-1 makes
  // the container itself able to hold the focus when it has no control, and data-eq-trap is what the
  // focus manager's driver finds after each pass (dom/focus-manager.ts, #1899). A non-modal layer (toasts) is none of this,
  // and a closed one is not a dialog RIGHT NOW — it is hidden, out of hit-testing and focus.
  const modalAndOpen = node.modal !== false && node.open !== false;
  if (modalAndOpen) {
    // C# twin: alertdialog is the assertive sibling; the label is the dialog's NAME.
    layer.attributes['role'] = node.alert === true ? 'alertdialog' : 'dialog';
    layer.attributes['aria-modal'] = 'true';
    if (node.label) layer.attributes['aria-label'] = node.label;
    layer.attributes['tabindex'] = '-1';
    layer.attributes['data-eq-trap'] = '';
  }
  if (node.motion) {
    // Keep-mounted open/close (C# twin): the layer fades both ways; closed is hidden, so it leaves
    // hit-testing and the focus order, and inert, so its controls are no stops of the focus manager's: a node in it
    // is shown, and its autofocus asks, each time the layer opens, as on Photon, which draws no closed layer.
    if (node.open === false) layer.attributes['inert'] = '';
    appendDeclarations(layer, {
      transition: motionTransition(node.motion, false, node.open !== false),
      ...(node.open === false
        ? { opacity: '0', visibility: 'hidden', 'pointer-events': 'none' }
        : {}),
    });
  }
  // A layer of a live tree is SHOWN before it lowers, so its components build in the slot that keeps
  // them (C# twin); a frame that lowers no layer leaves the slot to be taken out at its end.
  // A layer is a room of its own: no box outside it claims a mark inside it (C# twin, #3011).
  const room = { ...context, cutout: null };
  const stage = node.motion && node.open === false ? { ...room, offstage: true } : room;
  const child = lowerNode(showLayer(node, node.child, context), stage, null, path + '/0');
  if (child) layer.children.push(child);
  return layer;
}

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerOverlay`.
 */
const overlayStrategy: LoweringStrategy<'overlay'> = {
  lower: (node, context, _horizontalAxis, path) => lowerOverlay(node, context, path),
  settle: (node, lowered, mark) => {
    if (node.modal !== false && node.open !== false) containerLowered(mark, lowered);
    else boundaryLowered(mark);
  },
};

registerLowering('overlay', overlayStrategy);
