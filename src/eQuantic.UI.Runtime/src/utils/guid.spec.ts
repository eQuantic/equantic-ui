import { describe, expect, it } from 'vitest';
import { box, compareTo, GUID, isBoxOf, unbox } from './box';
import { equals } from './equals';
import { format } from './format';
import { guidText, isGuidText } from './guid';
import { sameKey } from './key-equality';

const id = '0f8fad5b-d9cb-469f-a165-70867728950e';

describe('a Guid in a format of its own (#3339)', () => {
  it.each([
    ['N', '0f8fad5bd9cb469fa16570867728950e'],
    ['D', id],
    ['B', `{${id}}`],
    ['P', `(${id})`],
    ['X', '{0x0f8fad5b,0xd9cb,0x469f,{0xa1,0x65,0x70,0x86,0x77,0x28,0x95,0x0e}}'],
  ])('writes %s, in either case', (letter, text) => {
    expect(guidText(id, letter)).toBe(text);
    expect(guidText(id, letter.toLowerCase())).toBe(text);
    expect(format(box(id, GUID), letter)).toBe(text);
  });

  it('writes its text for no format, and refuses any other', () => {
    expect([guidText(id, null), guidText(id, undefined), guidText(id, '')]).toEqual([id, id, id]);
    for (const refused of ['Q', 'NN', ' '])
      expect(() => guidText(id, refused)).toThrow('Format string can be only');
  });
});

describe('a Guid held as an object (#3382)', () => {
  it('is no text, and equals a Guid alone', () => {
    const held = box(id, GUID);
    expect(isBoxOf(held, GUID)).toBe(true);
    expect(isBoxOf(id, GUID)).toBe(false);
    expect([
      equals(held, id),
      equals(id, held),
      equals(held, box(id, GUID)),
      sameKey(held, id),
    ]).toEqual([false, false, true, false]);
    expect([`${held}`, JSON.stringify(held)]).toEqual([id, `"${id}"`]);
  });

  it('is unboxed from its box, or from a text written as .NET writes a Guid', () => {
    expect([unbox(box(id, GUID), GUID), unbox(id, GUID)]).toEqual([id, id]);
    for (const other of ['x', id.toUpperCase(), `{${id}}`, 1]) {
      expect(isGuidText(other)).toBe(false);
      expect(() => unbox(other, GUID)).toThrow("to type 'System.Guid'");
    }
  });

  it('compares by its text, and refuses another type', () => {
    const one = box(id, GUID);
    expect([
      compareTo(one, box('7c9e6679-7425-40de-944b-e07fc1f90ae7', GUID)),
      compareTo(one, box(id, GUID)),
      compareTo(one, null),
    ]).toEqual([-1, 0, 1]);
    expect(() => compareTo(one, id)).toThrow("Object must be of type GUID. (Parameter 'value')");
  });
});
