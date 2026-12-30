/**
 * What in a lowered tree takes the keyboard (#2433, C# twin: `Focusables`): a scroll view that holds nothing of the
 * kind becomes a Tab stop itself, so what counts as a stop decides it.
 */
import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../../core/types';
import { autofocusText, holdsDisabled, holdsFocusable } from './focusables';

const node = (tag: string, attributes: Record<string, string> = {}, children: HtmlNode[] = []): HtmlNode =>
  ({ tag, attributes, events: {}, children }) as unknown as HtmlNode;

describe('what takes the keyboard in a lowered tree (#2433)', () => {
  it('finds a control inside', () => {
    expect(holdsFocusable(node('div', {}, [node('span'), node('button')]))).toBe(true);
  });

  it('finds no stop in a disabled control, whatever its tabindex, as a browser gives it none', () => {
    expect(holdsFocusable(node('div', {}, [node('button', { disabled: '' })]))).toBe(false);
    expect(holdsFocusable(node('div', {}, [node('input', { disabled: '', tabindex: '0' })]))).toBe(false);
  });

  it('counts an element given a place in the Tab order, and a link that goes somewhere', () => {
    expect(holdsFocusable(node('div', { tabindex: '0' }))).toBe(true);
    expect(holdsFocusable(node('div', { tabindex: '-1' }))).toBe(false);
    expect(holdsFocusable(node('a', { href: '/x' }))).toBe(true);
    expect(holdsFocusable(node('a'))).toBe(false);
  });

  it('finds a control nobody can use now, by its disabled or by what it says (#1900)', () => {
    expect(holdsDisabled(node('div', {}, [node('span'), node('input', { disabled: '' })]))).toBe(true);
    expect(holdsDisabled(node('div', { role: 'treeitem', 'aria-disabled': 'true' }))).toBe(true);
    expect(holdsDisabled(node('div', {}, [node('button'), node('div', { 'aria-disabled': 'false' })]))).toBe(false);
  });
});

/** The C# twin's cases are AFieldsAutofocusOnTheServersPageTests, on trees the vocabulary lowers to. */
describe('the first stop of a Focus that asks for the keyboard (#1900)', () => {
  /** The tags of what `autofocus` is written on, each with its type. */
  function asking(tree: HtmlNode): string[] {
    autofocusText(tree);
    const found: string[] = [];
    const walk = (at: HtmlNode): void => {
      if (at.attributes?.['autofocus'] != null) found.push(`${at.tag} ${at.attributes['type'] ?? ''}`.trim());
      for (const child of at.children ?? []) walk(child);
    };
    walk(tree);
    return found;
  }

  it('is marked when a person types into it, whatever its kind', () => {
    for (const type of ['text', 'tel', 'password'])
      expect(asking(node('div', {}, [node('span'), node('input', { type })]))).toEqual([`input ${type}`]);
    expect(asking(node('div', {}, [node('textarea')]))).toEqual(['textarea']);
    expect(asking(node('input', { type: 'text' })), 'the element itself').toEqual(['input text']);
  });

  it('is left alone when it is anything else, and so is the field after it', () => {
    for (const first of [node('button'), node('input', { type: 'checkbox' }), node('a', { href: '/x' }), node('div', { tabindex: '0' })])
      expect(asking(node('div', {}, [first, node('input', { type: 'text' })])), first.tag).toEqual([]);
  });

  it('passes over what Tab does not stop at', () => {
    const later = node('input', { type: 'password' });
    expect(asking(node('div', {}, [node('input', { type: 'text', disabled: '' }), later]))).toEqual(['input password']);
  });
});
