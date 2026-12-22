/**
 * The hand-written twins of the vocabulary's records that carry an `equals` of their own. `$eq.equals` hands it whatever
 * an `object` holds, so each answers false for a value of another type, as .NET's `Equals(object)` does: one with the
 * same members included, and without reading a member the other value lacks.
 */

import { describe, expect, it } from 'vitest';
import { equals } from '../utils/equals';
import { BoxConstraints, ColorToken, Point } from './value-types';

/** A type of the app's own with the members of the vocabulary's. */
class Limits {
  minWidth = 1;
  maxWidth = 2;
  minHeight = 3;
  maxHeight = 4;
}

describe('a twin with an equals of its own, beside a value of another type', () => {
  const twins: Array<
    [name: string, twin: BoxConstraints | ColorToken, same: BoxConstraints | ColorToken]
  > = [
    ['BoxConstraints', new BoxConstraints(1, 2, 3, 4), new BoxConstraints(1, 2, 3, 4)],
    [
      'ColorToken',
      new ColorToken({ r: 1, g: 2, b: 3, a: 255 }, { r: 4, g: 5, b: 6, a: 255 }),
      new ColorToken({ r: 1, g: 2, b: 3, a: 255 }, { r: 4, g: 5, b: 6, a: 255 }),
    ],
  ];

  it.each(twins)('%s equals its own kind and nothing else', (_name, twin, same) => {
    expect(equals(twin, same)).toBe(true);
    for (const other of [new Limits(), { ...twin }, new Point(1, 2), 'text', 5, null, undefined]) {
      expect(twin.equals(other)).toBe(false);
      expect(equals(twin, other)).toBe(false);
    }
  });
});
