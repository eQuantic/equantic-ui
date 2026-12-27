import { describe, expect, it } from 'vitest';
import { lowerVisualNode } from './lowering';
import type { LoweringContext } from './lowering';
import { photonTheme } from './design-system.generated';
import type { HtmlNode } from '../core/types';
import {
  Adjustable,
  Column,
  DescriptionPart,
  ExcludeSemantics,
  Group,
  LabelPart,
  LiveRegion,
  MergeSemantics,
  Pressable,
  Progress,
  Row,
  Text,
} from './vocabulary';
import type { VisualNodeValue } from './nodes';
import { Overlay } from './overlay-nodes';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

const text = (content: string) => new Text(content, 'bodyM', photonTheme.textPrimary);
const line = (...children: unknown[]) => {
  const row = new Row(8);
  for (const child of children) row.add(child as never);
  return row;
};
const lower = (node: unknown) => lowerVisualNode(node as VisualNodeValue, ctx);

/** Every element of a lowered tree, each with the elements around it, outermost first. */
function* walk(node: HtmlNode, above: HtmlNode[] = []): Generator<{ node: HtmlNode; above: HtmlNode[] }> {
  yield { node, above };
  for (const child of node.children) yield* walk(child, [...above, node]);
}

/** The text a node holds, as a reader would read a part named by `aria-labelledby`. */
function said(node: HtmlNode): string {
  if (node.tag === '#text') return node.textContent ?? '';
  if (node.attributes['aria-label']) return ` ${node.attributes['aria-label']} `;
  return node.children.map(said).join(node.tag === 'div' ? ' ' : '');
}

/** The name a stop's `aria-labelledby` gives it in `tree`. */
function nameOf(stop: HtmlNode, tree: HtmlNode): string {
  const byId = new Map<string, HtmlNode>();
  for (const { node } of walk(tree)) if (node.attributes['id']) byId.set(node.attributes['id'], node);
  return (stop.attributes['aria-labelledby'] ?? '')
    .split(' ')
    .filter((id) => id)
    .map((id) => said(byId.get(id)!))
    .join(' ')
    .replace(/\s+/g, ' ')
    .trim();
}

/**
 * The browser's half of a merged subtree (C# twin: MergedReading, held to the same markup by the
 * component-parity fixture). What the fixture cannot say is drawn here: the shapes a hidden part must
 * never take, and a merge inside a merge.
 */
describe('a merged subtree on the web', () => {
  it('never hides a control inside an element that would otherwise be one part', () => {
    // A progress bar's host has a role of its own, so it would be read as one part, and a button inside it
    // would go hidden with it while it still took a Tab.
    const tree = lower(new MergeSemantics(line(text('Upload'), new Progress(line(text('42%'), new Pressable(text('Cancel')))))));

    const button = [...walk(tree)].find(({ node }) => node.tag === 'button');
    expect(button).toBeDefined();
    expect(button!.above.some((node) => node.attributes['aria-hidden'] === 'true')).toBe(false);
    expect(button!.node.attributes['aria-hidden']).toBeUndefined();
  });

  it('takes an inner merge group as its own: one stop, named by both', () => {
    const tree = lower(new MergeSemantics(line(new MergeSemantics(line(text('Wi-Fi'), text('On'))), text('Home'))));

    const groups = [...walk(tree)].filter(({ node }) => node.attributes['role'] === 'group');
    expect(groups).toHaveLength(1);
    expect(nameOf(groups[0].node, tree)).toBe('Wi-Fi On Home');
  });

  it('keeps what an inner merge named its control by', () => {
    const tree = lower(
      new MergeSemantics(line(text('Home'), new MergeSemantics(line(text('Wi-Fi'), new Pressable(text('Join')))))),
    );

    const button = [...walk(tree)].find(({ node }) => node.tag === 'button')!.node;
    expect(nameOf(button, tree)).toBe('Home Wi-Fi Join');
    expect([...walk(tree)].some(({ node }) => node.attributes['role'] === 'group')).toBe(false);
  });
});

/**
 * The words an attribute's ids give a stop, as a browser reads them: what is hidden inside an element an id points at is
 * left out, unless the id points at the hidden element itself.
 */
function heard(stop: HtmlNode, tree: HtmlNode, attribute = 'aria-labelledby'): string {
  const byId = new Map<string, HtmlNode>();
  for (const { node } of walk(tree)) if (node.attributes['id']) byId.set(node.attributes['id'], node);
  const read = (node: HtmlNode, hidden: boolean): string => {
    if (node.tag === '#text') return node.textContent ?? '';
    if (node.attributes['aria-label']) return node.attributes['aria-label'];
    return node.children
      .filter((child) => hidden || child.attributes['aria-hidden'] !== 'true')
      .map((child) => read(child, hidden))
      .join(' ');
  };
  return (stop.attributes[attribute] ?? '')
    .split(' ')
    .filter((id) => id)
    .map((id) => read(byId.get(id)!, byId.get(id)!.attributes['aria-hidden'] === 'true'))
    .join(' ')
    .replace(/\s+/g, ' ')
    .trim();
}

/** The element with `role` in a lowered tree, innermost first when several have it. */
const withRole = (tree: HtmlNode, role: string): HtmlNode => {
  const found = [...walk(tree)].filter(({ node }) => node.attributes['role'] === role).pop();
  expect(found, `an element with role="${role}"`).toBeDefined();
  return found!.node;
};

/** The elements of a lowered tree with a role a reader meets: none is hidden, nor inside what is. */
const met = (tree: HtmlNode): HtmlNode[] =>
  [...walk(tree)]
    .filter(({ node, above }) => [...above, node].every((its) => its.attributes['aria-hidden'] !== 'true'))
    .map(({ node }) => node)
    .filter((node) => node.attributes['role']);

/**
 * A part names a nameable by its words, and a merge hides the words it reads (#2856): whichever is around the other, the
 * nameable keeps its name, and a container the merge read whole is heard once, in the merge.
 */
describe('a merge and a part that names', () => {
  const plan = () => new LabelPart(text('Plan'));
  const column = (...children: unknown[]) => {
    const node = new Column(8);
    for (const child of children) node.add(child as never);
    return node;
  };
  const containers: [string, string, (content: unknown, label?: string) => unknown][] = [
    ['a set of radios', 'radiogroup', (content, label) => new Adjustable(content as never, () => {}, null, 'radiogroup', null, 'vertical', label)],
    ['a group', 'group', (content, label) => Object.assign(new Group(content as never), { label })],
    ['a live region', 'status', (content, label) => Object.assign(new LiveRegion(content as never), { label })],
  ];
  for (const [what, role, container] of containers)
    for (const level of [undefined, 2]) {
      const merged = (inside: unknown) => {
        const tree = lower(new MergeSemantics(line(inside, text('Billing')), level ?? null));
        return { tree, stop: level ? withRole(tree, 'heading') : tree };
      };
      const where = level ? 'a merge that is a heading' : 'a merge';

      it(`hears ${what} a part names once, in ${where}`, () => {
        const { tree, stop } = merged(container(column(plan(), text('Monthly'))));

        expect(heard(stop, tree)).toBe('Plan Monthly Billing');
        expect(met(tree)).toEqual([stop]);
      });

      it(`hears ${what} its author named once, in ${where}`, () => {
        const { tree, stop } = merged(container(text('Monthly'), 'Plan'));

        expect(heard(stop, tree)).toBe('Plan Monthly Billing');
        expect(met(tree)).toEqual([stop]);
      });

      it(`hears ${what} named twice by its part alone, in ${where}`, () => {
        const { tree, stop } = merged(container(column(plan(), text('Monthly')), 'Settings'));

        expect(heard(stop, tree)).toBe('Plan Monthly Billing');
      });

      it(`hears ${what} by its label when its part says nothing, in ${where}`, () => {
        const silent = new LabelPart(new ExcludeSemantics(text('JD')));
        const { tree, stop } = merged(container(column(silent, text('Monthly')), 'Settings'));

        expect(heard(stop, tree)).toBe('Settings Monthly Billing');
      });

      it(`leaves ${what} that holds a control its role and its name inside ${where}`, () => {
        const { tree } = merged(container(column(plan(), new Pressable(text('Monthly'), () => {}))));

        const named = met(tree).find((node) => node.attributes['role'] === role)!;
        expect(named, 'the container is still met, since hiding it would hide the control').toBeDefined();
        expect(heard(named, tree)).toBe('Plan');
      });
    }

  it('leaves a control that is no stop of the merge the name its part gave it', () => {
    const check = new Pressable(text('Send news'), () => {});
    const other = Object.assign(new Pressable(new Row(8), () => {}), { role: 'checkbox', selected: true });
    const tree = lower(new MergeSemantics(column(check, column(other, new LabelPart(text('Weekly'))))));

    expect(heard(withRole(tree, 'checkbox'), tree)).toBe('Weekly');
  });

  it('names the control that is its stop by the words of its part once, in their place', () => {
    const check = Object.assign(new Pressable(new Row(8), () => {}), { role: 'checkbox', selected: true });
    const tree = lower(new MergeSemantics(column(line(check, new LabelPart(text('I accept'))), text('the terms'))));

    expect(heard(withRole(tree, 'checkbox'), tree)).toBe('I accept the terms');
  });

  it('names a dialog by a title that is a merge', () => {
    const title = new MergeSemantics(line(text('Rename'), text('file')));
    const tree = lower(new Overlay(column(new LabelPart(title), text('The name is shared.'))));

    expect(heard(withRole(tree, 'dialog'), tree)).toBe('Rename file');
  });

  it('names a dialog by a title that is a heading, and by what stands beside it', () => {
    const title = line(new MergeSemantics(text('Rename'), 2), new ExcludeSemantics(text('JD')), text('file'));
    const tree = lower(new Overlay(column(new LabelPart(title))));

    expect(heard(withRole(tree, 'dialog'), tree)).toBe('Rename file');
  });

  it('names a dialog by a title that is a merge around a named group, by that name alone, as with no merge', () => {
    const group = Object.assign(new Group(line(text('beta'))), { label: 'Acme' });
    const tree = lower(new Overlay(column(new LabelPart(new MergeSemantics(line(group, new Group(text('cloud')))))) ));

    expect(heard(withRole(tree, 'dialog'), tree)).toBe('Acme cloud');
  });

  it('names a group by a part inside a merge that holds the part alone', () => {
    const tree = lower(new Group(column(new MergeSemantics(line(text('Your'), plan())), text('Monthly'))));

    expect(heard(tree, tree)).toBe('Plan');
  });

  it('describes a dialog by a merge as well', () => {
    const note = new DescriptionPart(new MergeSemantics(line(text('It cannot'), text('be undone'))));
    const tree = lower(new Overlay(column(new LabelPart(text('Delete?')), note)));

    expect(heard(withRole(tree, 'dialog'), tree, 'aria-describedby')).toBe('It cannot be undone');
  });
});
