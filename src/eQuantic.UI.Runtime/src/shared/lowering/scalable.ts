/**
 * The lowering of what two fingers scale (C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerScalable`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { recognizersOf } from '../../dom/gesture-arena';
import { ScaleGestureRecognizer } from '../components/ScaleGestureRecognizer';
import type { ScalableNode } from '../nodes';
import { Size } from '../value-types';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { semanticsHost } from './semantics';
import { lowerNode } from './walk';

/**
 * A group a reader names and walks into, one stop of the keyboard's whose plus and minus zoom it, around the detector that
 * hears the fingers (#1663). `touch-action` leaves a finger's pan to the browser and takes the pinch from it, which would
 * zoom the page. A key pressed on something inside is that thing's.
 */
export function lowerScalable(node: ScalableNode, context: LoweringContext, path: string): HtmlNode {
  const attributes = { role: 'group', tabindex: '0', 'aria-keyshortcuts': 'Plus -' };
  const host = semanticsHost(node.child, attributes, node.label, true, 'div', false, 'pan-x pan-y');
  host.events['keydown'] = ((event: KeyboardEvent) => {
    if (event.target !== event.currentTarget || event.ctrlKey || event.altKey || event.metaKey) return;
    const step = ScaleGestureRecognizer.stepOf(event.key);
    const detector = (event.currentTarget as Element).firstElementChild;
    if (step === null || !detector) return;
    event.preventDefault();
    const { width, height } = detector.getBoundingClientRect();
    for (const recognizer of recognizersOf(detector))
      if (recognizer instanceof ScaleGestureRecognizer) recognizer.zoom(step, new Size(Math.fround(width), Math.fround(height)));
  }) as unknown as EventHandler;
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerScalable`.
 */
const scalableStrategy: LoweringStrategy<'scalable'> = { lower: (node, context, _horizontalAxis, path) => lowerScalable(node, context, path) };

registerLowering('scalable', scalableStrategy);
