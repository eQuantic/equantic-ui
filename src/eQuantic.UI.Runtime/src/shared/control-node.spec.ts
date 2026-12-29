import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { SIMULATED_FOCUSED, SIMULATED_HOVERED, SIMULATED_PRESSED } from './lowering/styles';
import {
  CONTROL_FOCUS,
  CONTROL_PRESSED,
  NODE_FOCUS,
  NODE_HOVER,
  NODE_PRESSED,
  effectiveStyle,
  stateSelector,
  stateStyle,
} from './style-atomizer';
import { Box, BoxStyle, Column, Control, Pressable, Simulated, StyleDiff, type VisualChild } from './vocabulary';

/**
 * A control of several nodes (#2602), on the client lowering. The C# `ControlNodeRealizerTests` pin the same selectors
 * on the realizer, and `ControlNodeNativeTests` the same scenarios on Photon.
 */
describe('a control of several nodes', () => {
  const classes = (node: HtmlNode): string[] => (node.attributes['class'] ?? '').split(' ');
  const at = (node: HtmlNode, ...path: number[]): HtmlNode => path.reduce((held, i) => held.children[i] as HtmlNode, node);
  const part = (height = 20) =>
    new Box(
      new BoxStyle({
        height,
        hover: new StyleDiff({ opacity: 0.75 }),
        focus: new StyleDiff({ opacity: 0.5 }),
        pressed: new StyleDiff({ opacity: 0.25 }),
      }),
    );
  const column = (...children: VisualChild[]): Column => {
    const made = new Column(0);
    made.children.push(...children);
    return made;
  };
  const states = (box: HtmlNode, families: string[]): string[] => families.map((family) => stateStyle(box, family));

  it('is a host that draws no box, and carries its marker', () => {
    const host = new Control(part()).render();
    expect(classes(host)).toContain('eq-control');
    expect(effectiveStyle(host)).toBe('display: contents');
    expect(host.children).toHaveLength(1);
  });

  it('writes the three families of its own for a box in it', () => {
    const box = at(new Control(part()).render(), 0);
    expect(states(box, [NODE_HOVER, NODE_FOCUS, NODE_PRESSED])).toEqual(['opacity: 0.75', 'opacity: 0.5', 'opacity: 0.25']);
    expect(states(box, [':hover', CONTROL_FOCUS, CONTROL_PRESSED])).toEqual(['', '', '']);
  });

  it('orders them by weight: the class written two, three and four times', () => {
    expect(stateSelector(NODE_HOVER, 'a')).toBe(':where(.eq-control:hover) .a.a:not(:where(.eq-control:not(:hover) .a))');
    // A control nested in it, disabled or not, keeps its focus and its press from it.
    const focused = '.eq-control:has(:focus-visible):not(:has(:is(.eq-control, .eq-control-disabled) :focus-visible))';
    expect(stateSelector(NODE_FOCUS, 'a')).toBe(`:where(${focused}) .a.a.a:not(:where(${focused} .eq-control .a))`);
    const pressed = '.eq-control:active:not(:has(:is(.eq-control, .eq-control-disabled):active))';
    expect(stateSelector(NODE_PRESSED, 'a')).toBe(`:where(${pressed}) .a.a.a.a:not(:where(${pressed} .eq-control .a))`);
  });

  it('leaves a box in a pressable inside it to the pressable', () => {
    const box = at(new Control(new Pressable(part(), () => {})).render(), 0, 0);
    expect(states(box, [CONTROL_PRESSED, NODE_PRESSED])).toEqual(['opacity: 0.25', '']);
  });

  it('takes a box from the pressable around it', () => {
    const box = at(new Pressable(new Control(part()), () => {}).render(), 0, 0);
    expect(states(box, [CONTROL_PRESSED, NODE_PRESSED])).toEqual(['', 'opacity: 0.25']);
  });

  it('writes no state when disabled, pictured or real, up to an enabled control in it', () => {
    const host = new Simulated(
      SIMULATED_HOVERED | SIMULATED_FOCUSED | SIMULATED_PRESSED,
      new Control(column(part(), new Pressable(part(30), () => {})), true),
    ).render();
    expect(classes(host)).not.toContain('eq-control');
    expect(classes(host)).toContain('eq-control-disabled');
    const direct = at(host, 0, 0);
    expect(effectiveStyle(direct)).not.toContain('opacity');
    expect(states(direct, [':hover', NODE_HOVER, NODE_FOCUS, NODE_PRESSED])).toEqual(['', '', '', '']);
    expect(stateStyle(at(host, 0, 1, 0), CONTROL_PRESSED)).toBe('opacity: 0.25');
  });

  it('writes no hover in a disabled pressable', () => {
    const button = new Pressable(part(), () => {});
    button.disabled = true;
    expect(states(at(button.render(), 0), [':hover'])).toEqual(['']);
  });

  it('pictures its state in its boxes, and not in the part that is a control', () => {
    const host = new Simulated(
      SIMULATED_PRESSED,
      new Control(column(part(), new Pressable(part(30), () => {}))),
    ).render();
    expect(effectiveStyle(at(host, 0, 0))).toContain('opacity: 0.25');
    const nested = at(host, 0, 1, 0);
    expect(effectiveStyle(nested)).not.toContain('opacity');
    expect(stateStyle(nested, CONTROL_PRESSED)).toBe('opacity: 0.25');
  });
});
