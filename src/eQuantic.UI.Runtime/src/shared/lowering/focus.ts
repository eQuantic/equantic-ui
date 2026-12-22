/**
 * The lowering of a focus node and of a focus scope (C# twin: `WebLoweringVisitor.Focus.cs`, `LowerFocus` and
 * `LowerFocusScope`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { FocusNodeState, installFocusManager, type FocusHostAnswer } from '../../dom/focus-manager';
import { FocusAttachment } from '../components/FocusAttachment';
import type { FocusScopeValueNode, FocusValueNode, VisualNodeValue } from '../nodes';
import { nodeStateFor, positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { element, sizeValue } from './styles';
import { lowerNode } from './walk';
import { capsAt, fills } from './containers';

/**
 * The focus of a subtree (#1897, the C# LowerFocus twin): a layout-transparent host marked `data-eq-focus` for the
 * focus manager's driver (dom/focus-manager.ts), which asks it through `eq-focus` for the node it stands for, its
 * `onFocusChange` and its autofocus, as the gesture arena asks a detector for its recognizers. Given no node, the one
 * kept at its position stands (Flutter's `Focus` makes one in its `State`); a knob given a value is written onto the
 * node at every build. Around a child that lowered to nothing Tab reaches, the host is a stop of its own, unless the
 * node may not take the focus: then it is no stop, and a press does not focus it either.
 */
export function lowerFocus(node: FocusValueNode, context: LoweringContext, path: string): HtmlNode {
  const host = focusHost(node.child, 'node');
  // What the server's lowering reads too (C# `LowerFocus`), so the markup it writes is the markup this hydrates.
  let mayTakeFocus = node.canRequestFocus ?? node.focusNode?.canRequestFocus ?? true;
  if (typeof document !== 'undefined') {
    const focusNode = nodeStateFor(positionOf(context.frame, node), FocusNodeState).nodeFor(node.focusNode);
    if (node.canRequestFocus != null) focusNode.canRequestFocus = node.canRequestFocus;
    if (node.skipTraversal != null) focusNode.skipTraversal = node.skipTraversal;
    answerFocus(host, new FocusAttachment(focusNode, node.onFocusChange ?? null, node.autofocus === true));
    mayTakeFocus = focusNode.canRequestFocus;
  }
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  if ((!child || !takesFocus(child)) && mayTakeFocus) host.attributes['tabindex'] = '0';
  return host;
}

/** The scope of a subtree (#1897, the C# LowerFocusScope twin): the same host, marked as a scope, and never a stop. */
export function lowerFocusScope(node: FocusScopeValueNode, context: LoweringContext, path: string): HtmlNode {
  const host = focusHost(node.child, 'scope');
  if (typeof document !== 'undefined') {
    const scope = nodeStateFor(positionOf(context.frame, node), FocusNodeState).scopeFor(node.node);
    if (node.traversalEdgeBehavior != null) scope.traversalEdgeBehavior = node.traversalEdgeBehavior;
    if (node.directionalTraversalEdgeBehavior != null) {
      scope.directionalTraversalEdgeBehavior = node.directionalTraversalEdgeBehavior;
    }
    answerFocus(host, new FocusAttachment(scope, node.onFocusChange ?? null, node.autofocus === true));
  }
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/** The layout-transparent div a focus node lowers to, carrying its child's width contract (C# twin: FocusHost). */
function focusHost(child: VisualNodeValue, mark: 'node' | 'scope'): HtmlNode {
  const fill = fills(child);
  const cap = capsAt(child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    height: fill.height ? '100%' : undefined,
  });
  host.attributes['data-eq-focus'] = mark;
  return host;
}

/** The host answers the driver with what its latest build wrote; installing the driver on the way. */
function answerFocus(host: HtmlNode, attachment: FocusAttachment): void {
  host.events['eq-focus'] = ((ev: Event) => {
    (ev as CustomEvent<FocusHostAnswer>).detail.attachment = attachment;
  }) as unknown as EventHandler;
  installFocusManager();
}

/**
 * Whether a lowered subtree holds an element the keyboard reaches by Tab of its own: the HTML standard's focusable
 * areas the SDK can write, read from the element and its attributes, which is what the browser decides by. The C#
 * twin (`TakesFocus`) reads the same node shape by the same rule.
 */
function takesFocus(node: HtmlNode): boolean {
  if (takesFocusItself(node)) return true;
  for (const child of node.children ?? []) if (takesFocus(child)) return true;
  return false;
}

function takesFocusItself(node: HtmlNode): boolean {
  const attributes = node.attributes ?? {};
  const has = (name: string) => attributes[name] !== undefined && attributes[name] !== null;
  const tabIndex = attributes['tabindex'];
  if (tabIndex !== undefined && tabIndex !== null) {
    const index = Number.parseInt(tabIndex, 10);
    return Number.isNaN(index) || index >= 0;
  }
  const editable = attributes['contenteditable'];
  if (editable !== undefined && editable !== null && editable !== 'false') return true;
  switch (node.tag) {
    case 'a':
    case 'area':
      return has('href');
    case 'button':
    case 'select':
    case 'textarea':
      return !has('disabled');
    case 'input':
      return !has('disabled') && attributes['type'] !== 'hidden';
    case 'iframe':
    case 'summary':
      return true;
    case 'audio':
    case 'video':
      return has('controls');
    default:
      return false;
  }
}

/**
 * C# twin: `WebLoweringVisitor.Focus.cs`, `LowerFocus`.
 */
const focusStrategy: LoweringStrategy<'focus'> = { lower: (node, context, _horizontalAxis, path) => lowerFocus(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Focus.cs`, `LowerFocusScope`.
 */
const focusScopeStrategy: LoweringStrategy<'focusScope'> = { lower: (node, context, _horizontalAxis, path) => lowerFocusScope(node, context, path) };

registerLowering('focus', focusStrategy);
registerLowering('focusScope', focusScopeStrategy);
