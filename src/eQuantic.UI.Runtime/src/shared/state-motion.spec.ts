import { describe, expect, it } from 'vitest';
import { lowerVisualNode } from './lowering';
import { photonTheme } from './design-system.generated';
import { Border, StyleChannels } from './value-types';
import { withPatch } from '../eq';
import type { LoweringContext } from './lowering';
import type { VisualNodeValue } from './nodes';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

/** Every rule the lowering has written, as text. */
function css(): string {
  return [...document.querySelectorAll('style')]
    .flatMap((element) => [...(element.sheet?.cssRules ?? [])].map((rule) => rule.cssText))
    .join('\n');
}

function lower(node: unknown): Record<string, string | undefined> {
  return lowerVisualNode(node as VisualNodeValue, ctx).attributes;
}

/** The declarations of the classes a node carries, in any family. */
function rulesOf(node: unknown): string {
  const classes = (lower(node)['class'] ?? '').split(' ').filter((name) => name.length > 0);
  return css()
    .split('\n')
    .filter((rule) => classes.some((name) => new RegExp(`\\.${name}(?![\\w-])`).test(rule)))
    .join('\n');
}

const linear = { x1: 0, y1: 0, x2: 1, y2: 1 };
const over = (channels: number, durationMs: number) => ({ channels, durationMs, easing: linear });
const ms = (value: number) => `calc(${value}ms * var(--eq-motion, 1))`;
const curve = 'cubic-bezier(0, 0, 1, 1)';
const box = (style: unknown) => ({ nodeKind: 'box', style });

/** The twin of `StateMotionRealizerTests`: the same strings (#2728, #3012). */
describe('an entry per channel and a state motion (C# cross-pin)', () => {
  it('writes two motions as one list, each property once, the later entry winning', () => {
    const transition = { ...over(StyleChannels.colors, 100), others: [over(StyleChannels.corners, 400)] };
    const colours = ['background-color', 'background-image', 'border-color', 'color', 'fill', 'stroke'];
    const list = `${colours.map((property) => `${property} ${ms(100)} ${curve}`).join(', ')}, border-radius ${ms(400)} ${curve}`;
    expect(rulesOf(box({ transition }))).toContain(list);
    expect(rulesOf(box({ transition: { ...over(StyleChannels.colors, 100), others: [over(StyleChannels.all, 400)] } }))).not.toContain(
      ms(100),
    );
  });

  it('leaves a snapped property out, and writes no list where all are', () => {
    const snapped = rulesOf(box({ transition: { ...over(StyleChannels.all, 200), others: [over(StyleChannels.colors, 0)] } }));
    expect(snapped).toContain(`opacity ${ms(200)}`);
    expect(snapped).not.toContain('background-color');
    const snaps = { ...over(StyleChannels.all, 200), others: [over(StyleChannels.all, 0)] };
    expect(rulesOf(box({ transition: snaps }))).toContain('transition: none');
  });

  it('says none on every list of several entries that all snap, and keeps the bytes of one', () => {
    const snaps = { ...over(StyleChannels.all, 200), others: [over(StyleChannels.all, 0)] };
    const slot = lowerVisualNode(
      box({
        width: { kind: 'fixed', value: 10 },
        height: { kind: 'fixed', value: 10 },
        border: withPatch(new Border(1, photonTheme.textPrimary), { align: 'outside' }),
        transition: snaps,
        pressed: { width: 20, height: 20 },
      }) as unknown as VisualNodeValue,
      ctx,
    );
    const rules = (node: { attributes: Record<string, string | undefined> }) => {
      const classes = (node.attributes['class'] ?? '').split(' ').filter((name) => name.length > 0);
      return css()
        .split('\n')
        .filter((rule) => classes.some((name) => new RegExp(`\\.${name}(?![\\w-])`).test(rule)))
        .join('\n');
    };
    expect(rules(slot)).toContain('transition: none');
    expect(rules(slot.children[0])).toContain('transition: none');
    expect(rulesOf(box({ transition: snaps, collapsed: { opacity: 0 } }))).toContain('transition: none');
    expect(rulesOf(box({ transition: over(StyleChannels.all, 0) }))).toContain(`background-color ${ms(0)}`);
    expect(rulesOf(box({ opacity: 0.5 }))).not.toContain('transition');
  });

  it('writes the delay of an open and close motion', () => {
    const delayed = { channels: StyleChannels.opacity, durationMs: 100, delayMs: 40, easing: linear };
    const waiting = `${ms(100)} ${curve} ${ms(40)}`;
    lower({
      nodeKind: 'anchored',
      anchor: { nodeKind: 'text', content: 'd', role: 'label' },
      panel: { nodeKind: 'text', content: 'q', role: 'label' },
      motion: delayed,
    });
    expect(css()).toContain(`transition: opacity ${waiting}, transform ${waiting}, visibility ${waiting}`);
  });

  it('writes a state motion as a custom property per channel, at rest and in the state rule', () => {
    const rules = rulesOf(
      box({
        opacity: 0.2,
        transition: over(StyleChannels.opacity, 100),
        hover: { opacity: 1, transition: over(StyleChannels.opacity, 400) },
      }),
    );
    expect(rules).toContain(`--eq-glide-opacity: ${ms(100)} ${curve}`);
    expect(rules).toContain('transition: opacity var(--eq-glide-opacity)');
    expect(rules).toMatch(/:hover[^{]*\{ ?--eq-glide-opacity: calc\(400ms/);
    expect(rules).not.toContain('--eq-glide-colors');
  });

  it('lists a channel only a state glides, with no time at rest', () => {
    const rules = rulesOf(box({ focus: { foreground: photonTheme.textPrimary, transition: over(StyleChannels.colors, 45) } }));
    expect(rules).toContain('--eq-glide-colors: 0s');
    expect(rules).toContain('color var(--eq-glide-colors)');
    expect(rules).toContain(`--eq-glide-colors: ${ms(45)} ${curve}`);
  });

  it('gives the slot, the outline and the type their channel property', () => {
    const slot = lowerVisualNode(
      box({
        width: { kind: 'fixed', value: 10 },
        height: { kind: 'fixed', value: 10 },
        transition: over(StyleChannels.colors | StyleChannels.size, 100),
        pressed: { width: 20, height: 20, transition: over(StyleChannels.colors | StyleChannels.size, 400) },
      }) as unknown as VisualNodeValue,
      ctx,
    );
    const classes = (slot.attributes['class'] ?? '').split(' ');
    const rules = css()
      .split('\n')
      .filter((rule) => classes.some((name) => name.length > 0 && rule.includes(`.${name}`)))
      .join('\n');
    expect(rules).toContain(
      'transition: width var(--eq-glide-size), height var(--eq-glide-size), max-width var(--eq-glide-size), max-height var(--eq-glide-size)',
    );
    expect(rules).toContain(`--eq-glide-size: ${ms(100)} ${curve}`);
    expect(rules).toContain(`--eq-glide-size: ${ms(400)} ${curve}`);
  });

  it('writes no custom property for states that state no motion', () => {
    expect(rulesOf(box({ transition: over(StyleChannels.colors, 100), hover: { opacity: 0.5 } }))).not.toContain('--eq-glide');
  });

  it('fades an anchored panel on one motion and moves it on another', () => {
    const transition = { ...over(StyleChannels.opacity, 100), others: [over(StyleChannels.transform, 300)] };
    lower({
      nodeKind: 'anchored',
      anchor: { nodeKind: 'text', content: 't', role: 'label' },
      panel: { nodeKind: 'text', content: 'p', role: 'label' },
      motion: transition,
    });
    expect(css()).toContain(`transition: opacity ${ms(100)} ${curve}, transform ${ms(300)} ${curve}, visibility ${ms(100)} ${curve}`);
  });
});
