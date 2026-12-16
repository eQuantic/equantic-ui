/**
 * A tooltip's description follows the words of its LOWERED panel (#1613, decision 8), the C# twin of
 * `DialogsAndNoticesTakeTheDevelopersContentRealizerTests`. The id hashed the node tree before it was lowered, which
 * sees no words inside a component, so two tooltips whose messages were components shared one id and the second
 * anchor was described by the first panel's words.
 */
import { describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import type { HtmlNode } from '../core/types';
import { lowerVisualNode } from './lowering';
import { ambientLoweringContext } from './photon-context';
import { Anchored, Column, Pressable, Text } from './vocabulary';
import type { VisualNodeValue } from './nodes';

/** An app's own component: it draws its words only once it is built. */
class Words extends StatefulComponent {
  constructor(private readonly words: string) {
    super();
  }

  build(): VisualNodeValue {
    return new Text(this.words, 'caption') as unknown as VisualNodeValue;
  }
}

const trigger = (name: string) => new Pressable(new Text(name, 'label'), () => {}, { label: name });

const tooltip = (name: string, message: unknown) =>
  new Anchored(trigger(name), message as never, 'bottomStart', null, 4, false, null, false, true, 'none', -1, true);

/** The tooltip's host, its anchor and its panel. */
function lowered(node: unknown): { anchor: HtmlNode; panel: HtmlNode } {
  const host = lowerVisualNode(node as VisualNodeValue, ambientLoweringContext());
  return { anchor: host.children[0], panel: host.children[host.children.length - 1] };
}

function* walk(node: HtmlNode): Generator<HtmlNode> {
  yield node;
  for (const child of node.children) yield* walk(child);
}

function said(node: HtmlNode): string {
  return (node.textContent ?? '') + node.children.map(said).join('');
}

describe('a tooltip whose message is a component (#1613)', () => {
  it('TwoTooltipsWhoseMessagesAreComponentsDescribeTheirOwnAnchors', () => {
    const first = lowered(tooltip('Save', new Words('Saves the draft')));
    const second = lowered(tooltip('Discard', new Words('Discards the draft')));

    expect(first.panel.attributes['id']).toMatch(/^eq-tip-/);
    expect(second.panel.attributes['id']).not.toBe(first.panel.attributes['id']);
    expect(first.anchor.attributes['aria-describedby']).toBe(first.panel.attributes['id']);
    expect(second.anchor.attributes['aria-describedby']).toBe(second.panel.attributes['id']);
    expect(said(second.panel), 'the id names the panel holding its own words').toBe('Discards the draft');
  });

  it('a message of plain text keeps the id it always had', () => {
    // The literal the C# twin pins: a string message and a component that says the same words answer alike.
    const plain = lowered(tooltip('hover', new Text('the tip', 'caption')));
    const built = lowered(tooltip('hover', new Words('the tip')));

    expect(plain.panel.attributes['id']).toBe('eq-tip-1xtgw69');
    expect(built.panel.attributes['id']).toBe('eq-tip-1xtgw69');
  });

  it('a panel with no words is named by its place in the tree, not by the hash of nothing', () => {
    const empty = lowered(tooltip('Save', new Text('', 'caption')));
    expect(empty.panel.attributes['id']).toMatch(/^eq-tip-at-/);
    expect(empty.anchor.attributes['aria-describedby']).toBe(empty.panel.attributes['id']);

    const column = new Column(0);
    column.add(tooltip('One', new Text('', 'caption')) as never);
    column.add(tooltip('Two', new Text('', 'caption')) as never);
    const host = lowerVisualNode(column as unknown as VisualNodeValue, ambientLoweringContext());
    const ids = [...walk(host)].filter((node) => node.attributes['role'] === 'tooltip').map((node) => node.attributes['id']);
    expect(ids).toHaveLength(2);
    expect(ids[0], 'two panels that say nothing are still two panels').not.toBe(ids[1]);
  });
});
