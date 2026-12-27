import { describe, expect, it } from 'vitest';
import { lowerVisualNode } from './lowering';
import type { LoweringContext } from './lowering';
import { photonTheme } from './design-system.generated';
import type { HtmlNode } from '../core/types';
import { Group, Image, Link, MergeSemantics, Pressable, Row, Semantics, Text, TextRun } from './vocabulary';
import type { VisualNodeValue } from './nodes';
import { thrownType } from '../utils/test-thrown-type';
import { withPatch } from '../utils/with-patch';

/**
 * A MERGED SUBTREE CAN BE ONE HEADING, on the browser's half (#1611; C# cross-pin: MergeAsHeadingSemanticsTests and the
 * component parity fixture, which holds the two producers to the same markup).
 *
 * The host's tag is decided AFTER the child is lowered, from the markup this lowering wrote: an `h{level}` when
 * everything inside is phrasing content, a `div` with `role="heading"` and `aria-level` when it is not. One heading
 * with one name either way, which the hydrated page must write as the server did.
 */
const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

const text = (content: string, role = 'bodyM') => new Text(content, role, photonTheme.textPrimary);
const line = (...children: unknown[]) => {
  const row = new Row(8);
  for (const child of children) row.add(child as never);
  return row;
};
const lower = (node: unknown) => lowerVisualNode(node as VisualNodeValue, ctx);

function* walk(node: HtmlNode): Generator<HtmlNode> {
  yield node;
  for (const child of node.children) yield* walk(child);
}

/** The text a part holds, as a reader would read it when `aria-labelledby` names it. */
function said(node: HtmlNode): string {
  if (node.tag === '#text') return node.textContent ?? '';
  if (node.attributes['aria-label']) return ` ${node.attributes['aria-label']} `;
  if (node.tag === 'img') return ` ${node.attributes['alt'] ?? ''} `;
  return node.children.map(said).join(node.tag === 'div' ? ' ' : '');
}

function nameOf(stop: HtmlNode, tree: HtmlNode): string {
  const byId = new Map<string, HtmlNode>();
  for (const node of walk(tree)) if (node.attributes['id']) byId.set(node.attributes['id'], node);
  return (stop.attributes['aria-labelledby'] ?? '')
    .split(' ')
    .filter((id) => id)
    .map((id) => said(byId.get(id)!))
    .join(' ')
    .replace(/\s+/g, ' ')
    .trim();
}

const headings = (tree: HtmlNode) =>
  [...walk(tree)].filter((node) => /^h[1-6]$/.test(node.tag) || node.attributes['role'] === 'heading');

describe('a merged subtree that is one heading, in the browser', () => {
  it('a text is an h1 around its span, named by the text', () => {
    const tree = lower(new MergeSemantics(text('Inbox', 'title'), 1));

    expect(tree.tag).toBe('h1');
    expect(headings(tree)).toHaveLength(1);
    expect(tree.attributes['role']).toBeUndefined();
    expect(nameOf(tree, tree)).toBe('Inbox');
  });

  it('a row of two texts is ONE div heading and no h1, named by both', () => {
    const tree = lower(new MergeSemantics(line(text('Acme', 'title'), text('beta', 'caption')), 1));

    expect(tree.tag).toBe('div');
    expect(tree.attributes['role']).toBe('heading');
    expect(tree.attributes['aria-level']).toBe('1');
    expect(headings(tree)).toHaveLength(1);
    expect(nameOf(tree, tree)).toBe('Acme beta');
  });

  it('an image alone is an h1 named by its label', () => {
    const tree = lower(new MergeSemantics(new Image('logo.png', 96, 24, 'cover', 'Acme'), 1));

    expect(tree.tag).toBe('h1');
    expect(nameOf(tree, tree)).toBe('Acme');
  });

  it('a control inside stays a control, no part of the name', () => {
    const tree = lower(new MergeSemantics(line(text('Inbox', 'title'), new Pressable(text('Close'))), 2));

    expect(tree.attributes['role']).toBe('heading');
    expect(tree.attributes['aria-level']).toBe('2');
    expect(nameOf(tree, tree)).toBe('Inbox');
    const button = [...walk(tree)].find((node) => node.tag === 'button')!;
    expect(button.attributes['aria-hidden']).toBeUndefined();
    expect(button.attributes['aria-labelledby']).toBeUndefined();
  });

  it.each(['', '  '])('a heading with nothing to say (%j) is no heading: neither the tag nor the role', (title) => {
    const tree = lower(new MergeSemantics(text(title, 'title'), 1));

    expect(tree.tag).toBe('div');
    expect(headings(tree)).toHaveLength(0);
    expect(tree.attributes['role']).toBeUndefined();
    expect(tree.attributes['aria-labelledby']).toBeUndefined();
  });

  it('a heading of controls alone is no heading, and the control keeps its own name', () => {
    const tree = lower(new MergeSemantics(line(new Pressable(text('Choose an account'))), 1));

    expect(headings(tree)).toHaveLength(0);
    expect(tree.attributes['role']).toBeUndefined();
    expect(tree.attributes['aria-level']).toBeUndefined();
    const button = [...walk(tree)].find((node) => node.tag === 'button')!;
    expect(button.attributes['aria-hidden']).toBeUndefined();
    expect(button.attributes['aria-labelledby']).toBeUndefined();
  });

  it('a title that is a link is a heading named by its words, and the link is not hidden', () => {
    const title = new Text('', 'title', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
      withPatch(new TextRun('Acme', null, false), { destination: '/home' }),
    ]);
    const tree = lower(new MergeSemantics(title, 1));

    expect(tree.tag).toBe('h1');
    expect(nameOf(tree, tree)).toBe('Acme');
    expect([...walk(tree)].some((node) => node.tag === 'a')).toBe(true);
    expect([...walk(tree)].some((node) => node.attributes['aria-hidden'] === 'true')).toBe(false);
  });

  it.each([
    ['a part', Semantics],
    ['a group', Group],
  ])('%s its author named over a control names the heading, and is not hidden', (_, Named) => {
    const tree = lower(new MergeSemantics(new Named(new Link('/', new Image('/logo.png', 96, 24)), { label: 'Acme' }), 1));

    expect(tree.attributes['role']).toBe('heading');
    expect(tree.attributes['aria-level']).toBe('1');
    expect(nameOf(tree, tree)).toBe('Acme');
    expect([...walk(tree)].some((node) => node.attributes['aria-hidden'] === 'true')).toBe(false);
  });

  it('a group its author named names the heading with no control in it', () => {
    const tree = lower(new MergeSemantics(new Group(line(text('beta')), { label: 'Acme' }), 1));

    expect(tree.attributes['role']).toBe('heading');
    expect(nameOf(tree, tree)).toBe('Acme beta');
    const group = [...walk(tree)].find((node) => node.attributes['role'] === 'group')!;
    expect(group.attributes['aria-hidden'], 'or a reader lands on it and hears "Acme" again').toBe('true');
  });

  it('a link its author named names the heading around a merge that holds it', () => {
    const logo = new Semantics(new Link('/', new Image('/logo.png', 96, 24)), { label: 'Acme' });
    const tree = lower(new MergeSemantics(new MergeSemantics(logo), 1));

    expect(headings(tree)).toHaveLength(1);
    expect(nameOf(tree, tree)).toBe('Acme');
  });

  it('a picture named with spaces is no heading, and no stop either', () => {
    const tree = lower(new MergeSemantics(new Image('/logo.png', 96, 24, 'cover', '  '), 1));

    expect(headings(tree)).toHaveLength(0);
    expect([...walk(tree)].find((node) => node.tag === 'img')!.attributes['aria-hidden']).toBe('true');
  });

  it.each([
    ['a named group over a control', () => new Group(new Pressable(text('Choose'), () => {}), { label: 'Acme' })],
    [
      'a text that is a link, after a control',
      () =>
        line(
          new Pressable(text('Choose'), () => {}),
          new Text('', 'title', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
            withPatch(new TextRun('Acme', null, false), { destination: '/home' }),
          ]),
        ),
    ],
  ])('%s that an inner merge took names no heading around it', (_, inner) => {
    expect(headings(lower(new MergeSemantics(new MergeSemantics(inner()), 1)))).toHaveLength(0);
  });

  it('a linked text an inner merge took names no heading around it', () => {
    const linked = new Text('', 'title', photonTheme.textPrimary, 0, null, false, false, null, 0, false, false, [
      new TextRun('Welcome to '),
      withPatch(new TextRun('Acme', null, false), { destination: '/home' }),
    ]);
    const tree = lower(new MergeSemantics(new MergeSemantics(linked), 1));

    expect(headings(tree)).toHaveLength(0);
    const link = [...walk(tree)].find((node) => node.tag === 'a')!;
    expect(nameOf(link, tree)).toBe('Welcome to Acme');
  });

  it('no level is a merge that is no heading', () => {
    const tree = lower(new MergeSemantics(text('Inbox', 'title')));

    expect(tree.tag).toBe('div');
    expect(tree.attributes['role']).toBe('group');
    expect(headings(tree)).toHaveLength(0);
  });

  it('a payload that predates the level, or carries one HTML does not have, is no heading', () => {
    for (const level of [undefined, null, 0, 7, 1.5, 'x']) {
      const node = { nodeKind: 'mergeSemantics', headingLevel: level, child: text('Inbox', 'title') };
      expect(headings(lower(node))).toHaveLength(0);
    }
  });

  it('refuses a level outside 1 to 6, as the C# constructor does', () => {
    for (const level of [0, 7, -1, 1.5]) {
      expect(thrownType(() => new MergeSemantics(text('x'), level))).toBe('System.ArgumentOutOfRangeException');
    }
    expect(new MergeSemantics(text('x')).headingLevel).toBeNull();
    expect(new MergeSemantics(text('x'), 3).headingLevel).toBe(3);
  });
});
