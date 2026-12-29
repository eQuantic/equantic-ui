/**
 * How an element of the page says which focus node it stands for (#1897). It registers no lowering, so a lowering that
 * is no focus node's own, a surface's text door, reaches it without loading the focus nodes' (#1900).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { installFocusManager, type FocusHostAnswer } from '../../dom/focus-manager';
import type { FocusAttachment } from '../components/FocusAttachment';

/**
 * The host answers the driver with what its latest build wrote; installing the driver on the way. A code surface's and a
 * sheet's text door answers with the node its model holds: it is where their keyboard is.
 */
export function answerFocus(host: HtmlNode, attachment: FocusAttachment): void {
  host.events['eq-focus'] = ((ev: Event) => {
    (ev as CustomEvent<FocusHostAnswer>).detail.attachment = attachment;
  }) as unknown as EventHandler;
  installFocusManager();
}
