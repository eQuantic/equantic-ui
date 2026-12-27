/**
 * What in a lowered tree takes the keyboard (#2433, C# twin: `Focusables`): a scroll view that holds nothing of the
 * kind becomes a Tab stop itself, so what counts as a stop decides it.
 */
import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../../core/types';
import { holdsFocusable } from './focusables';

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
});
