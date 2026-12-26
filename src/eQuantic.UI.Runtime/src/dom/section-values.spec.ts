/**
 * What leaves the section it was drawn in keeps what the section says: a layer that plays its exit, and the copy of a
 * carried item. Both are laid under the document's body, where they would read the page's direction, faces and spacing.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import { sortableTheme } from '../shared/theme-slots';
import { lift } from './carry';
import { Reconciler } from './reconciler';

const el = (tag: string, attributes: Record<string, string>, ...children: HtmlNode[]): HtmlNode =>
  ({ tag, attributes, events: {}, children }) as unknown as HtmlNode;

const SECTION = {
  dir: 'rtl',
  style: '--eq-font-family: "Brand"; --eq-font-mono: "Brand Mono"; --eq-space-s4: 20px; color: rgb(1, 2, 3)',
};

const section = (...children: HtmlNode[]): HtmlNode => el('div', SECTION, ...children);

function mounted(node: HtmlNode): { host: HTMLElement; reconciler: Reconciler } {
  const host = document.createElement('div');
  document.body.appendChild(host);
  const reconciler = new Reconciler();
  reconciler.reconcile(host, null, node);
  return { host, reconciler };
}

/** The section's values, read on an element laid under the body. */
function keepsTheSection(moved: HTMLElement): void {
  expect(moved.parentElement).toBe(document.body);
  expect(moved.getAttribute('dir')).toBe('rtl');
  expect(moved.style.getPropertyValue('--eq-font-family')).toBe('"Brand"');
  expect(moved.style.getPropertyValue('--eq-font-mono')).toBe('"Brand Mono"');
  expect(moved.style.getPropertyValue('--eq-space-s4')).toBe('20px');
  expect(moved.style.color).toBe('rgb(1, 2, 3)');
}

/** The nearest inline declaration of `name` on `element` or above it: what a browser inherits, which happy-dom does not
 * compute. It is read where the element stands when it is asked, so a layer asked after it left inherits nothing. */
function declared(element: Element, name: string): string {
  for (let at: Element | null = element; at; at = at.parentElement) {
    const value = (at as HTMLElement).style.getPropertyValue(name);
    if (value) return value;
  }
  return '';
}

/** What a property that asks for others answers, as a browser computes it: nothing for one there and empty, its fallback for one
 * that is not there. */
function asked(element: Element, value: string): string {
  const above: string[] = [];
  for (let at: Element | null = element; at; at = at.parentElement) above.push(at.getAttribute('style') ?? '');
  return value.replace(/var\((--[\w-]+), ?(\w+)\)/g, (_, name: string, fallback: string) =>
    above.some((style) => style.includes(`${name}: ;`)) ? '' : fallback);
}

beforeEach(() => {
  vi.spyOn(window, 'getComputedStyle').mockImplementation(
    (element: Element) =>
      ({
        font: declared(element, 'font'),
        color: declared(element, 'color'),
        // As a browser does: `dir="auto"` reads right to left here, whose text these cases do not write.
        direction: /^(rtl|auto)$/.test(element.closest('[dir]')?.getAttribute('dir') ?? '') ? 'rtl' : 'ltr',
        getPropertyValue: (name: string) => asked(element, declared(element, name)),
      }) as unknown as CSSStyleDeclaration,
  );
});

afterEach(() => {
  document.body.replaceChildren();
  vi.restoreAllMocks();
});

describe('what leaves its section', () => {
  it('a layer that plays its exit keeps what the section says', () => {
    const open = section(el('p', {}), el('div', { class: 'eq-overlay' }, el('div', { 'data-eq-exit': 'fade' })));
    const { host, reconciler } = mounted(open);

    reconciler.reconcile(host, open, section(el('p', {})));

    keepsTheSection(document.querySelector<HTMLElement>('[data-eq-exiting]')!);
  });

  it('the copy of a carried item keeps what the section says', () => {
    const { host } = mounted(section(el('div', { id: 'item' })));

    keepsTheSection(lift(host.querySelector<HTMLElement>('#item')!, sortableTheme({}), []));
  });

  it('the copy of a carried item breaks the words its item breaks, and no other (#2930)', () => {
    const { host } = mounted(el('div', { style: '--eq-line: ; --eq-hugs: ; color: red' }, el('div', { id: 'item' })));
    const item = host.querySelector<HTMLElement>('#item')!;

    // What it writes, since happy-dom keeps no property that is empty.
    const written = vi.spyOn(CSSStyleDeclaration.prototype, 'setProperty');

    lift(item, sortableTheme({}), []);

    expect(written.mock.calls.filter(([, value]) => value === ' ').map(([name]) => name)).toEqual(['--eq-line', '--eq-hugs']);
    expect(item.hasAttribute('style')).toBe(false);
  });

  it('a section that reads left to right inside a page that does not is kept too', () => {
    const open = section(el('div', { dir: 'ltr' }, el('div', { class: 'eq-overlay' }, el('div', { 'data-eq-exit': 'fade' }))));
    const { host, reconciler } = mounted(open);

    reconciler.reconcile(host, open, section(el('div', { dir: 'ltr' })));

    expect(document.querySelector('[data-eq-exiting]')!.getAttribute('dir')).toBe('ltr');
  });

  it('a direction the browser decided, by markup that says dir="auto", is kept', () => {
    const { host } = mounted(el('div', { dir: 'auto' }, el('div', { id: 'item' })));

    expect(lift(host.querySelector<HTMLElement>('#item')!, sortableTheme({}), []).style.direction).toBe('rtl');
  });
});
