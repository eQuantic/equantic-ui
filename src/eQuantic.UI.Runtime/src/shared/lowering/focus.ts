/**
 * The lowering of a focus node and of a focus scope (C# twin: `WebLoweringVisitor.Focus.cs`, `LowerFocus` and
 * `LowerFocusScope`).
 */

import type { HtmlNode } from '../../core/types';
import { FocusNodeState } from '../../dom/focus-manager';
import { FocusAttachment } from '../components/FocusAttachment';
import type { FocusScopeValueNode, FocusValueNode, VisualNodeValue } from '../nodes';
import { nodeStateFor, positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { STAND_IN, element, sizeValue } from './styles';
import { lowerNode } from './walk';
import { capsAt, drawsNoBox, fills, takeAllItAsksFor } from './containers';
import { answerFocus } from './focus-answer';
import { autofocusText, holdsDisabled, holdsFocusable } from './focusables';
import { mergeAtomicDeclaration } from '../style-atomizer';

/**
 * The focus of a subtree (#1897, the C# LowerFocus twin): a layout-transparent host marked `data-eq-focus` for the
 * focus manager's driver (dom/focus-manager.ts), which asks it through `eq-focus` for the node it stands for, its
 * `onFocusChange` and its autofocus, as the gesture arena asks a detector for its recognizers. Given no node, the one
 * kept at its position stands (Flutter's `Focus` makes one in its `State`); a knob given a value is written onto the
 * node at every build. Around a child that lowered to nothing Tab reaches, the host is a stop of its own, unless the
 * child holds a control nobody can use now, which Tab goes past and so past what is around it, or the node may not take
 * the focus: then it is no stop, and a press does not focus it either. One that asks for the focus as it appears writes
 * `autofocus` on a text field that is its first stop (#1900), which the browser focuses as it parses the server's page.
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
  if (child) hold(host, child);
  if (node.autofocus === true && mayTakeFocus && child) autofocusText(child);
  if (mayTakeFocus && !(child && (holdsFocusable(child) || holdsDisabled(child)))) host.attributes['tabindex'] = '0';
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
  if (child) hold(host, child);
  return host;
}

/**
 * The layout-transparent div a focus node lowers to, carrying its child's width contract as the child is written
 * (C# twin: FocusHost), which `hold` completes with what the child was drawn as.
 */
function focusHost(child: VisualNodeValue, mark: 'node' | 'scope'): HtmlNode {
  const fill = fills(child);
  const cap = capsAt(child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    height: fill.height ? '100%' : undefined,
  }, [], STAND_IN);
  host.attributes['data-eq-focus'] = mark;
  return host;
}

/** Puts what the child lowered to in its host, which takes the axes it fills: what a component fills is known only once
 * it has built, and most of what an app gives a focus to is one (a field, a picker, #1900). */
function hold(host: HtmlNode, child: HtmlNode): void {
  takeAllItAsksFor(host, child);
  // A field's shell is as tall as its container by its class, so its host hands it that height and keeps the field's own
  // as its least (C# twin).
  if (isAFieldsShell(child)) mergeAtomicDeclaration(host, 'height', '100%');
  host.children.push(child);
}

/** C# `IsAFieldsShell`: whether what a child lowered to is a field's shell, read through the elements that draw no box. */
function isAFieldsShell(node: HtmlNode): boolean {
  if (drawsNoBox(node)) {
    const inner = node.children.filter((child) => child.textContent === undefined);
    return inner.length === 1 && isAFieldsShell(inner[0]);
  }
  return (node.attributes['class'] ?? '').split(' ').includes('eq-field');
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
