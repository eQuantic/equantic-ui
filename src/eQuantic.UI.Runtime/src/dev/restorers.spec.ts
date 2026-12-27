import { describe, expect, it } from 'vitest';
import * as core from '../semantics/core';
import * as decimal from '../semantics/decimal';
import * as time from '../semantics/time';
import { restorerNamed, scalarNamed } from './restorers';

/** What a page's module can hydrate a scalar with: the restorers the domains export, which are the ones with a `restore`. */
const exported = Object.entries({ ...core, ...decimal, ...time }).filter(
  ([name, value]) => name.startsWith('$eq$hydrate$') && typeof (value as { restore?: unknown }).restore === 'function',
);

describe('the restorers a hot reload carries by name', () => {
  it('hold every scalar a page can hydrate, under the name the module imports it by', () => {
    // One the table lacks would leave a field's spec unwritten, and the field would come back as text after a reload.
    expect(exported).toHaveLength(10);
    for (const [name, restorer] of exported) {
      const scalar = scalarNamed(restorer as Parameters<typeof scalarNamed>[0]);
      expect(name).toBe(`$eq$hydrate$${scalar}`);
      expect(restorerNamed(scalar!)).toBe(restorer);
    }
  });
});
