import { describe, expect, it } from 'vitest';
import { NODE_KINDS } from './node-kinds.generated';
import './lowering';
import { strategyOf } from './lowering/registry';

/**
 * The suite that enumerates: the table's compile-time door (`satisfies` over `NodeKind`, so `tsc` names a kind with
 * no entry) cannot see an entry written past the types, and a union is erased at run time, so the generator also
 * writes the list of kinds (`NODE_KINDS`) for this suite to walk.
 */
describe('every node kind the vocabulary declares has a lowering', () => {
  it('the list is the vocabulary, and has no kind twice', () => {
    expect(NODE_KINDS.length).toBeGreaterThan(60);
    expect(new Set(NODE_KINDS).size).toBe(NODE_KINDS.length);
  });

  it.each([...NODE_KINDS])('%s has an entry in the table', (kind) => {
    expect(strategyOf(kind), `the table has no entry for the node kind '${kind}'`).toBeDefined();
  });

  it('answers nothing for a string that is no kind', () => {
    expect(strategyOf('holograph')).toBeUndefined();
  });
});
