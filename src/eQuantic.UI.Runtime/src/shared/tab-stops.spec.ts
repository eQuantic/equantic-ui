/**
 * What Tab does with an element (#2124): each case of `tab-stops.fixture.json`, which says what the browsers do, is read
 * the same way in the document, by the focus manager's driver, and in a lowered tree, where the lowering decides whether
 * something around it needs a stop of its own. The C# twin reads the same cases
 * (`ATabStopIsReadAsTheBrowserReadsItTests`), and `tests/e2e/tests/tab-stops.spec.ts` asks the browser.
 */
import { afterEach, describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { browserFocusablesUnder, focusablesUnder } from '../dom/focusables';
import { holdsFocusable, untabbable } from './lowering/focusables';
import fixture from './tab-stops.fixture.json';

interface Tree {
  tag: string;
  attributes: Record<string, string>;
  children?: Tree[];
}

const cases = (fixture as unknown as { cases: { name: string; tree: Tree; tab: boolean }[] }).cases;

function lowered({ tag, attributes, children = [] }: Tree): HtmlNode {
  return {
    tag,
    attributes: { ...attributes },
    events: {},
    children: children.map(lowered),
  } as unknown as HtmlNode;
}

function written({ tag, attributes, children = [] }: Tree): HTMLElement {
  const element = document.createElement(tag);
  for (const [name, value] of Object.entries(attributes)) element.setAttribute(name, value);
  element.append(...children.map(written));
  return element;
}

describe('a Tab stop is read as the browser reads it (#2124)', () => {
  afterEach(() => (document.body.innerHTML = ''));

  it('has cases of both answers', () => {
    expect(cases.filter((one) => one.tab).length).toBeGreaterThan(5);
    expect(cases.filter((one) => !one.tab).length).toBeGreaterThan(5);
  });

  it.each(cases)('$name', ({ tree, tab }) => {
    document.body.append(written(tree));
    expect(focusablesUnder(document).length > 0, 'the driver, in the document').toBe(tab);
    expect(
      browserFocusablesUnder(document).length > 0,
      'what the driver expects of the browser',
    ).toBe(tab);
    expect(holdsFocusable(lowered(tree)), 'the lowering, in the tree it wrote').toBe(tab);
  });

  it('takes out of the walk what was in it, and touches nothing else', () => {
    const page = lowered({
      tag: 'div',
      attributes: {},
      children: [
        { tag: 'button', attributes: { tabindex: 'abc' } },
        { tag: 'div', attributes: { tabindex: 'abc' } },
        { tag: 'summary', attributes: {} },
      ],
    });
    untabbable(page);
    expect(page.children.map((child) => child.attributes['tabindex'])).toEqual(['-1', 'abc', '-1']);
  });
});
