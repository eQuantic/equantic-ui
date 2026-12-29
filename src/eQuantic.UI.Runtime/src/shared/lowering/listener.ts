/**
 * The lowering of a raw pointer listener (C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerListener`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { installPointerListener } from '../../dom/pointer-listener';
import { installWheelListener, keepPageZoom } from '../../dom/wheel-listener';
import type { PointerEvent as HeardPointer } from '../value-types';
import type { ListenerNode } from '../nodes';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { element, sizeValue } from './styles';
import { lowerNode } from './walk';
import { capsAt, fills } from './containers';

/**
 * What hears the raw pointer over a subtree (#1562, the C# LowerListener twin): the same layout-transparent div as a
 * context target, marked `data-eq-listener` with its behaviour, which the pointer controller (dom/pointer-listener.ts)
 * hit-tests and tells as `eq-pointer`, turned here into the C# callback of the event's phase.
 */
export function lowerListener(node: ListenerNode, context: LoweringContext, path: string): HtmlNode {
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
  // A drag that went down on it holds the pointer (#1664): the pointer controller asks the browser's lock on it.
  if (node.holdsPointer) host.attributes['data-eq-holds-pointer'] = 'true';
  const callbacks: Partial<Record<string, ((event: HeardPointer) => void) | null | undefined>> = {
    down: node.onPointerDown,
    move: node.onPointerMove,
    up: node.onPointerUp,
    cancel: node.onPointerCancel,
    hover: node.onPointerHover,
    scroll: node.onPointerScroll,
    panZoomStart: node.onPointerPanZoomStart,
    panZoomUpdate: node.onPointerPanZoomUpdate,
    panZoomEnd: node.onPointerPanZoomEnd,
  };
  // It hears a trackpad's gesture (#1662): the controller tells it a swipe as that and not as a scroll, and a pinch over
  // it is its own and no zoom of the page.
  if (node.hearsPanZoom) {
    host.attributes['data-eq-pan-zoom'] = 'true';
    for (const type of ['wheel', 'gesturestart', 'gesturechange']) host.events[type] = keepPageZoom as unknown as EventHandler;
  }
  host.events['eq-pointer'] = ((ev: Event) => {
    const heard = (ev as CustomEvent<HeardPointer>).detail;
    callbacks[heard.phase]?.(heard);
  }) as unknown as EventHandler;
  installPointerListener();
  installWheelListener();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerListener`.
 */
const listenerStrategy: LoweringStrategy<'listener'> = { lower: (node, context, _horizontalAxis, path) => lowerListener(node, context, path) };

registerLowering('listener', listenerStrategy);
