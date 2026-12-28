/**
 * The lowering of a raw gesture detector (C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerRawGestureDetector`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { installGestureArena, type GestureRequest } from '../../dom/gesture-arena';
import { installTrackpadArena, keepTrackpad } from '../../dom/trackpad-arena';
import { TRACKPAD_EVENTS } from '../../dom/wheel-listener';
import type { GestureRecognizerFactory } from '../components/GestureRecognizerFactory';
import type { RawGestureDetectorNode } from '../nodes';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { element, sizeValue } from './styles';
import { lowerNode } from './walk';
import { capsAt, fills } from './containers';

/**
 * Gestures of the app's own over a subtree (#1563, the C# LowerRawGestureDetector twin): the same layout-transparent
 * div as a listener, marked with its behaviour as a listener is, so the browser's hit test reads it by the same
 * rule, and marked `data-eq-gestures` for the arena's controller (dom/gesture-arena.ts). The controller asks it for
 * its factories with `eq-gestures` before its recognizers hear anything, and this handler, which every build
 * replaces, answers with the ones the latest build wrote.
 */
export function lowerRawGestureDetector(node: RawGestureDetectorNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  host.attributes['data-eq-listener'] =
    node.behavior === 'opaque' ? 'opaque' : node.behavior === 'translucent' ? 'translucent' : 'defer';
  host.attributes['data-eq-gestures'] = '';
  const gestures = node.gestures ?? [];
  host.events['eq-gestures'] = ((ev: Event) => {
    (ev as CustomEvent<GestureRequest>).detail.gestures = gestures as readonly GestureRecognizerFactory[];
  }) as unknown as EventHandler;
  // A recognizer that takes a trackpad's gesture keeps the browser from scrolling and zooming on these (#1663).
  for (const type of TRACKPAD_EVENTS) host.events[type] = keepTrackpad as unknown as EventHandler;
  installGestureArena();
  installTrackpadArena();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerRawGestureDetector`.
 */
const rawGestureDetectorStrategy: LoweringStrategy<'rawGestureDetector'> = { lower: (node, context, _horizontalAxis, path) => lowerRawGestureDetector(node, context, path) };

registerLowering('rawGestureDetector', rawGestureDetectorStrategy);
