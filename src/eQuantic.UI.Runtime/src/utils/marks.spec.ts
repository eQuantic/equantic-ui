import { describe, expect, it } from 'vitest';
import { equals } from './equals';
import { format } from './format';
import { hash } from './hash';
import { sameKey } from './key-equality';
import {
  anonymousObject,
  asReference,
  held,
  heldText,
  isAnonymous,
  isReference,
  named,
  namedText,
  nameOf,
} from './marks';
import { collectionText, membersText, tupleText } from './plain-text';

describe('a value held as plain JavaScript, marked as what it is in .NET (#742, #954)', () => {
  it('compares and hashes a list that went into object by reference, and a tuple by its elements', () => {
    const a = asReference([1]);
    const b = asReference([1]);
    expect(isReference(a)).toBe(true);
    expect(equals(a, b)).toBe(false);
    expect(equals(a, a)).toBe(true);
    expect(sameKey(a, b)).toBe(false);
    expect(equals([1, 2], [1, 2])).toBe(true);
    expect(sameKey([1, 2], [1, 2])).toBe(true);
    const before = hash(a);
    a.push(2);
    expect(hash(a)).toBe(before);
  });

  it('leaves the mark out of the value: JSON, its keys and a copy never see it', () => {
    const list = asReference([1, 2]);
    expect(JSON.stringify(list)).toBe('[1,2]');
    expect(isReference([...list])).toBe(false);
    const anon = anonymousObject({ r: 1 });
    expect(Object.keys(anon)).toEqual(['r']);
    expect(JSON.stringify(anon)).toBe('{"r":1}');
    expect(isAnonymous({ ...anon })).toBe(false);
  });

  it('never finds an anonymous object equal to a value held as data of the same members', () => {
    const color = { r: 255, g: 255, b: 255, a: 255 };
    const anon = anonymousObject({ r: 255, g: 255, b: 255, a: 255 });
    expect(equals(color, anon)).toBe(false);
    expect(equals(anon, color)).toBe(false);
    expect(sameKey(color, anon)).toBe(false);
    expect(equals(anon, anonymousObject({ r: 255, g: 255, b: 255, a: 255 }))).toBe(true);
    expect(equals(color, { ...color })).toBe(true);
  });

  it('leaves a primitive alone', () => {
    expect(asReference('text')).toBe('text');
    expect(isReference('text')).toBe(false);
  });
});

describe('a value held with the text .NET writes for it (#2883, #2992)', () => {
  it('writes the name its type told, for a list, an array and a function', () => {
    const list = asReference([1], 'System.Int32[]');
    expect(format(list, null)).toBe('System.Int32[]');
    expect(isReference(list)).toBe(true);
    expect(format(held(() => 1, 'System.Action'), null)).toBe('System.Action');
  });

  it('writes what a function makes of the value as it is when it is written', () => {
    const pair = held([1, 0.1], (value) => tupleText(value, [null, 'single']));
    expect(format(pair, null)).toBe('(1, 0.1)');
    pair[0] = 2;
    expect(format(pair, null)).toBe('(2, 0.1)');
    const color = held({ r: 1, g: 2 }, (value) => `Color { ${membersText(value, ['R', 'G'])} }`);
    expect(format(color, null)).toBe('Color { R = 1, G = 2 }');
  });

  it('leaves the text out of the value, and out of its equality', () => {
    const color = held({ r: 1 }, 'Color');
    expect(JSON.stringify(color)).toBe('{"r":1}');
    expect(Object.keys(color)).toEqual(['r']);
    expect(equals(color, { r: 1 })).toBe(true);
    expect(heldText({ ...color })).toBeUndefined();
  });

  it('tells nothing of a null, an undefined and a primitive', () => {
    expect(held(null, 'x')).toBeNull();
    expect(held(undefined, 'x')).toBeUndefined();
    expect(held(1, 'x')).toBe(1);
    expect(heldText(null)).toBeUndefined();
    expect(heldText(1)).toBeUndefined();
  });

  it('writes a collection held as an interface by what it was told, by its own toString, or by the interface it is', () => {
    const named = asReference([1], 'System.Int32[]');
    expect(collectionText(named)).toBe('System.Int32[]');
    expect(collectionText([1, 2])).toBe('System.Collections.IEnumerable');
    expect(collectionText(new Set([1]))).toBe('System.Collections.IEnumerable');
    expect(collectionText(held(new Set([1]), 'Names'))).toBe('Names');
    expect(collectionText({ toString: () => 'mine' })).toBe('mine');
    expect(collectionText('text')).toBe('text');
    expect(collectionText(null)).toBe('');
  });

  it('never writes the items of a list nobody told the type of, and writes no text for a toString that answers null', () => {
    expect(format(asReference([1, 2]), null)).toBe('System.Collections.IEnumerable');
    expect(format({ toString: () => null }, null)).toBe('');
  });

  it('reads the bytes the platform made as the array .NET holds: by its name, never its items, and compared by reference', () => {
    const [bytes, others] = [new Uint8Array([97, 98]), new Uint8Array([97, 98])];
    expect(collectionText(bytes)).toBe('System.Collections.IEnumerable');
    expect(format(bytes, null)).toBe('System.Collections.IEnumerable');
    expect(collectionText(asReference(bytes, 'System.Byte[]'))).toBe('System.Byte[]');
    expect(isReference(bytes)).toBe(true);
    expect(equals(bytes, others)).toBe(false);
    expect(equals(bytes, bytes)).toBe(true);
    expect(sameKey(bytes, others)).toBe(false);
  });

  it('writes a set, a map and a query nobody told the type of by the interface each is, and a plain object as itself', () => {
    for (const untold of [new Set([1]), new Map(), (function* () { yield 1; })()])
      expect(format(untold, null)).toBe('System.Collections.IEnumerable');
    expect(format({ *[Symbol.iterator]() {}, toString: () => 'mine' }, null)).toBe('mine');
    expect(format({ a: 1 }, null)).toBe('[object Object]');
  });
});

describe('the name of an object of a generic type', () => {
  class Box {
    toString(): string {
      return nameOf(this);
    }
  }
  class Told extends Box {
    override toString(): string {
      return 'told';
    }
  }

  it('is the first it is given, which is the type it was made of', () => {
    const box = named(new Box(), 'Shop.Over`1[System.Int32]');
    expect(namedText(box, 'Shop.Box`1[System.Int32]')).toBe('Shop.Over`1[System.Int32]');
    expect(`${box}`).toBe('Shop.Over`1[System.Int32]');
  });

  it('is given where the object is printed, and read by whoever prints it next', () => {
    const box = new Box();
    expect(namedText(box, 'Shop.Box`1[System.Int32]')).toBe('Shop.Box`1[System.Int32]');
    expect(String(box)).toBe('Shop.Box`1[System.Int32]');
  });

  it('leaves a text of its own, and nothing for a null', () => {
    expect(namedText(new Told(), 'Shop.Box`1[System.Int32]')).toBe('told');
    expect(namedText(null, 'Shop.Box`1[System.Int32]')).toBe('');
    expect(named(null, 'Shop.Box`1[System.Int32]')).toBeNull();
  });
});
