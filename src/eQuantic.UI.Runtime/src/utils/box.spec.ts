import { describe, expect, it } from 'vitest';
import {
  box,
  Boxed,
  CHAR,
  compareTo,
  hasFlag,
  isBoxOf,
  isDefined,
  isItemOf,
  name,
  SINGLE,
  unbox,
  unboxed,
  unboxEnum,
  unboxTo,
  unboxTuple,
  values,
} from './box';
import { castTo } from './reference-cast';
import { Decimal, decConvert } from './decimal';
import { equals, equalsInstance } from './equals';
import { format } from './format';
import { hash } from './hash';
import { equatableCall, sameGeneric, sameKey } from './key-equality';
import { enumerable } from './linq';
import { itemOfAny, setItemOfAny } from './list-of-any';
import { asReference as reference, boxingItems, itemBoxOf } from './marks';
import { asDynamic, boxedAt, isPair, isTuple, pair, unboxAny } from './tuples';

/** The shapes the compiler writes for `enum Tone { Warm, Cool }`, `enum Other { Small }` and a flags enum. */
const tone = { names: ['Warm', 'Cool'], keys: ['warm', 'cool'], values: [0, 1], flags: false, digits: 8 };
const other = { names: ['Small'], keys: ['small'], values: [0], flags: false, digits: 8 };
const wide = { names: ['Low'], keys: ['low'], values: [-5n], flags: false, digits: 16 }; // a 64-bit enum's values are BigInts (#1248)
const perm = { names: ['None', 'Read', 'Write'], values: [0, 1, 2], flags: true, digits: 8 };

describe('a value boxed into object (#552, #768, #954)', () => {
  it('boxes a member and a float with their type, and leaves null and a box as they are', () => {
    const cool = box('cool', 'Tone', tone);
    expect(cool).toBeInstanceOf(Boxed);
    expect(box(cool, 'Tone', tone)).toBe(cool);
    expect(box(null, 'Tone', tone)).toBeNull();
    expect(box(undefined, SINGLE)).toBeUndefined();
  });

  it('writes the value it holds to JSON, so the wire does not move', () => {
    expect(JSON.stringify([box('cool', 'Tone', tone), box(0.5, SINGLE), box(3, 'Perm', perm)])).toBe('["cool",0.5,3]');
  });

  it('equals a box of its type holding its value, a float NaN its NaN, and nothing else', () => {
    expect(equals(box('warm', 'Tone', tone), box('warm', 'Tone', tone))).toBe(true);
    expect(equals(box('warm', 'Tone', tone), 'warm')).toBe(false);
    expect(equals(box(0, 'Other', other), box(0, 'Tone', tone))).toBe(false);
    expect(equals(box(Number.NaN, SINGLE), box(Number.NaN, SINGLE))).toBe(true);
    expect(sameKey(box('warm', 'Tone', tone), box('warm', 'Tone', tone))).toBe(true);
    expect(sameKey(box('warm', 'Tone', tone), 'warm')).toBe(false);
  });

  it('hashes as its value unboxed, an enum by its underlying value', () => {
    expect(hash(box('cool', 'Tone', tone))).toBe(hash(1));
    expect(hash(box('low', 'Wide', wide))).toBe(hash(-5n));
    expect(hash(box(0.5, SINGLE))).toBe(hash(0.5));
  });

  it('writes a member by its name and a float by its own digits, a format included', () => {
    expect(format(box('cool', 'Tone', tone), null)).toBe('Cool');
    expect(format(box('cool', 'Tone', tone), 'D')).toBe('1');
    expect(format(box(3, 'Perm', perm), null)).toBe('Read, Write');
    expect(format(box(Math.fround(0.1), SINGLE), null)).toBe('0.1');
    expect(String(box(Math.fround(0.1), SINGLE))).toBe('0.1');
  });

  it('unboxes to its own type and an enum to its underlying type, and refuses any other', () => {
    expect(unbox(box(0.5, SINGLE), SINGLE)).toBe(0.5);
    expect(() => unbox(box(0.5, SINGLE), 'System.Double')).toThrow("Unable to cast object of type 'System.Single' to type 'System.Double'.");
    expect(unbox(box('cool', 'Tone', tone), 'System.Int32')).toBe(1);
    expect(unbox(box('low', 'Wide', wide), 'System.Int64')).toBe(-5n);
    expect(() => unbox(box('cool', 'Tone', tone), 'System.Int64')).toThrow("Unable to cast object of type 'Tone' to type 'System.Int64'.");
    expect(unbox(7, 'System.Int32')).toBe(7);
    expect(unbox(null, 'System.Int32', true)).toBeNull();
    expect(() => unbox(null, 'System.Int32')).toThrow('Object reference not set to an instance of an object.');
    expect(unboxed(box('cool', 'Tone', tone))).toBe(1);
    expect(unboxed(box(0.5, SINGLE))).toBe(0.5);
  });

  it('refuses a value outside a box that cannot be the target, as its kind, fraction or range shows (#2488)', () => {
    const refused = (value: unknown, type: string, held: string) =>
      expect(() => unbox(value, type)).toThrow(`Unable to cast object of type '${held}' to type '${type}'.`);
    refused('text', 'System.Int32', 'System.String');
    refused(1.5, 'System.Int32', 'System.Double');
    refused(5n, 'System.Int32', 'System.Int64');
    refused(300, 'System.Byte', 'System.Int32');
    refused(-1, 'System.UInt32', 'System.Int32');
    refused(5, 'System.Int64', 'System.Int32');
    refused(-1n, 'System.UInt64', 'System.Int64');
    refused('ab', 'System.Char', 'System.String');
    refused(1, 'System.Boolean', 'System.Int32');
    refused(true, 'System.Double', 'System.Boolean');
    refused(1.5, 'System.Decimal', 'System.Double');
    refused(Decimal.from(1), 'System.Int32', 'System.Decimal');
    refused('x', 'System.Int32', 'System.String');
    expect(() => unbox('x', 'System.Int32', true)).toThrow("Unable to cast object of type 'System.String' to type 'System.Int32'.");
    // What the browser holds alike passes: an int is a double's number, and a float boxed in generic code is one.
    expect(unbox(2, 'System.Double')).toBe(2);
    expect(unbox(0.5, SINGLE)).toBe(0.5);
    expect(unbox(255, 'System.Byte')).toBe(255);
    expect(unbox(2n ** 64n - 1n, 'System.UInt64')).toBe(2n ** 64n - 1n);
    expect(unbox('x', 'System.Char')).toBe('x');
    const half = Decimal.from(1);
    expect(unbox(half, 'System.Decimal')).toBe(half);
  });

  it('unboxes to a struct of the app only an instance of its twin, and null only to a nullable one (#2488)', () => {
    class Point {}
    class Duo {}
    const point = new Point();
    expect(unboxTo(point, Point, 'Point')).toBe(point);
    expect(unboxTo(null, Point, 'Point', true)).toBeNull();
    expect(() => unboxTo(null, Point, 'Point')).toThrow('Object reference not set to an instance of an object.');
    expect(() => unboxTo('p', Point, 'Point')).toThrow("Unable to cast object of type 'System.String' to type 'Point'.");
    expect(() => unboxTo(new Duo(), Point, 'Point')).toThrow("Unable to cast object of type 'Duo' to type 'Point'.");
    expect(() => unboxTo(box('cool', 'Tone', tone), Point, 'Point')).toThrow("Unable to cast object of type 'Tone' to type 'Point'.");
  });

  it('casts to a reference type a value of it, null and an object of no class, and refuses any other (#3050)', () => {
    class Animal {}
    class Dog extends Animal {}
    const isDog = (value: unknown) => value instanceof Dog;
    const dog = new Dog();
    expect(castTo(dog, isDog, 'Dog')).toBe(dog);
    expect(castTo(null, isDog, 'Dog')).toBeNull();
    expect(castTo(undefined, isDog, 'Dog')).toBeUndefined();
    // What the server wrote of a value held as `object` is its members alone, which say no class.
    const sent = { name: 'Rex' };
    expect(castTo(sent, isDog, 'Dog')).toBe(sent);
    expect(() => castTo(new Animal(), isDog, 'Dog')).toThrow("Unable to cast object of type 'Animal' to type 'Dog'.");
    expect(() => castTo('Rex', isDog, 'Dog')).toThrow("Unable to cast object of type 'System.String' to type 'Dog'.");
    expect(() => castTo(2, isDog, 'Dog')).toThrow("Unable to cast object of type 'System.Int32' to type 'Dog'.");
    expect(() => castTo([dog], isDog, 'Dog')).toThrow('Unable to cast object of type');
    expect(() => castTo(box('cool', 'Tone', tone), isDog, 'Dog')).toThrow("Unable to cast object of type 'Tone' to type 'Dog'.");
  });

  it('casts to a string only a string, and null (#3050)', () => {
    expect(unbox('text', 'System.String', true)).toBe('text');
    expect(unbox(null, 'System.String', true)).toBeNull();
    expect(() => unbox(2, 'System.String', true)).toThrow("Unable to cast object of type 'System.Int32' to type 'System.String'.");
    expect(() => unbox(Decimal.from(1), 'System.String', true)).toThrow("Unable to cast object of type 'System.Decimal' to type 'System.String'.");
    expect(() => unbox(box('cool', 'Tone', tone), 'System.String', true)).toThrow("Unable to cast object of type 'Tone' to type 'System.String'.");
  });

  it('unboxes to an enum its own box, a box of another enum over the same type by number, and no string', () => {
    expect(unboxEnum(box('cool', 'Tone', tone), tone, 'Tone')).toBe('cool');
    expect(unboxEnum(box('small', 'Other', other), tone, 'Tone')).toBe('warm');
    expect(unboxEnum(1, tone, 'Tone')).toBe('cool');
    expect(() => unboxEnum('cool', tone, 'Tone')).toThrow("Unable to cast object of type 'System.String' to type 'Tone'.");
    expect(() => unboxEnum(box(0.5, SINGLE), tone, 'Tone')).toThrow("Unable to cast object of type 'System.Single' to type 'Tone'.");
  });

  it('answers the enum statics that take an object for its own box, and refuses another', () => {
    expect(isDefined(box('cool', 'Tone', tone), tone, 'object', 'Tone')).toBe(true);
    expect(isDefined('cool', tone, 'object', 'Tone')).toBe(false);
    expect(isDefined('Cool', tone, 'object', 'Tone')).toBe(true);
    expect(() => isDefined(box('small', 'Other', other), tone, 'object', 'Tone')).toThrow(
      "Object must be the same type as the enum. The type passed in was 'Other'; the enum type was 'Tone'.",
    );
    expect(name(box('cool', 'Tone', tone), tone, 'object', 'Tone')).toBe('Cool');
    expect(values(tone, 'Tone').every((value) => isBoxOf(value, 'Tone'))).toBe(true);
    expect(values(tone)).toEqual(['warm', 'cool']);
  });

  it('tests a value held as object for its type', () => {
    expect(isBoxOf(box('cool', 'Tone', tone), 'Tone')).toBe(true);
    expect(isBoxOf(box('small', 'Other', other), 'Tone')).toBe(false);
    expect(isBoxOf('cool', 'Tone')).toBe(false);
  });
});

/** `Enum e = Tone.Cool`: the calls `Enum` declares, on the box (#2499). */
describe('a member held as Enum', () => {
  const high = { names: ['None', 'Low', 'Top'], values: [0, 1, 0x80000000], flags: true, digits: 8, unsigned: true };
  const long = { names: ['Low', 'Top'], values: [1n, 0x8000000000000000n], flags: true, digits: 16, unsigned: true };

  it('has a flag whose every bit it has, one with no bits and a high one included', () => {
    expect(hasFlag(box(3, 'Perm', perm), box(2, 'Perm', perm))).toBe(true);
    expect(hasFlag(box(1, 'Perm', perm), box(3, 'Perm', perm))).toBe(false);
    expect(hasFlag(box(1, 'Perm', perm), box(0, 'Perm', perm))).toBe(true);
    expect(hasFlag(box(0x80000001, 'High', high), box(0x80000000, 'High', high))).toBe(true);
    expect(hasFlag(box(1, 'High', high), box(0x80000000, 'High', high))).toBe(false);
    expect(hasFlag(box(0x8000000000000001n, 'Long', long), box(0x8000000000000000n, 'Long', long))).toBe(true);
    expect(hasFlag(box('cool', 'Tone', tone), box('cool', 'Tone', tone))).toBe(true);
  });

  it('refuses a flag of another enum, a null one and a call through null, as .NET does', () => {
    expect(() => hasFlag(box(1, 'Perm', perm), box('cool', 'Tone', tone))).toThrow(
      "The argument type, 'Tone', is not the same as the enum type 'Perm'.",
    );
    expect(() => hasFlag(box(1, 'Perm', perm), null)).toThrow("Value cannot be null. (Parameter 'flag')");
    expect(() => hasFlag(null, box(1, 'Perm', perm))).toThrow('Object reference not set to an instance of an object.');
  });

  it('compares by its value, after a null, and refuses a value of any other type', () => {
    const cool = box('cool', 'Tone', tone);
    expect([compareTo(cool, box('warm', 'Tone', tone)), compareTo(cool, cool), compareTo(cool, null)]).toEqual([1, 0, 1]);
    expect(compareTo(box('warm', 'Tone', tone), cool)).toBe(-1);
    expect(() => compareTo(cool, box('small', 'Other', other))).toThrow("The type passed in was 'Other'; the enum type was 'Tone'.");
    expect(() => compareTo(cool, 'cool')).toThrow("The type passed in was 'System.String'; the enum type was 'Tone'.");
    expect(() => compareTo(null, cool)).toThrow('Object reference not set to an instance of an object.');
  });

  it('compares a float with one held in a box, a NaN before every number', () => {
    const half = box(0.5, SINGLE);
    expect([compareTo(half, box(0.25, SINGLE)), compareTo(half, half), compareTo(half, null)]).toEqual([1, 0, 1]);
    const nan = box(Number.NaN, SINGLE);
    expect([compareTo(nan, half), compareTo(half, nan), compareTo(nan, nan)]).toEqual([-1, 1, 0]);
    expect(() => compareTo(half, 0.5)).toThrow('Object must be of type Single.');
  });

  it('orders by its number and joins a text as its text', () => {
    const key = (value: unknown) => value as number;
    expect(key(box(9, SINGLE)) < key(box(10, SINGLE))).toBe(true);
    expect(key(box('warm', 'Tone', tone)) < key(box('cool', 'Tone', tone))).toBe(true);
    expect(key(box(0x7000000000000000n, 'Long', long)) < key(box(0x8000000000000000n, 'Long', long))).toBe(true);
    expect('' + key(box('cool', 'Tone', tone)) + `|${key(box(0.1, SINGLE))}`).toBe('Cool|0.1');
  });

  it('is converted to a decimal by its number, a float by its own digits', () => {
    expect(decConvert(box(Math.fround(0.1), SINGLE)).toString()).toBe('0.1');
    expect(decConvert(box('cool', 'Tone', tone)).toString()).toBe('1');
    expect(decConvert(box(0x8000000000000000n, 'Long', long)).toString()).toBe('9223372036854775808');
  });

  it('answers a typed Equals with what it holds, and stays itself where generic code compares boxes', () => {
    const typed = equatableCall('System.IEquatable<T>|System.Single');
    expect(equalsInstance(box(0.5, SINGLE), 0.5, typed)).toBe(true);
    expect(equalsInstance(box(0.5, SINGLE), 0.25, typed)).toBe(false);
    expect(sameGeneric(box('cool', 'Tone', tone), 'cool')).toBe(false);
  });
});

describe('a char and a tuple held as an object', () => {
  const char = (value: string) => box(value, CHAR) as Boxed;

  it('is a char and not its text', () => {
    expect(char('a').equals(char('a'))).toBe(true);
    expect(char('a').equals('a')).toBe(false);
    expect(isBoxOf(char('a'), CHAR)).toBe(true);
    expect(isBoxOf('a', CHAR)).toBe(false);
    expect(`${char('a')}|${JSON.stringify([char('a')])}|${char('a').getHashCode() === hash('a')}`).toBe('a|["a"]|true');
  });

  it('unboxes to a char alone, and a text that is one passes as it did', () => {
    expect(unbox(char('a'), CHAR)).toBe('a');
    expect(unbox('a', CHAR)).toBe('a');
    expect(() => unbox('ab', CHAR)).toThrow("Unable to cast object of type 'System.String' to type 'System.Char'.");
    expect(() => unbox(char('a'), 'System.Int32')).toThrow("Unable to cast object of type 'System.Char' to type 'System.Int32'.");
  });

  it('compares by its code, and refuses a value of another type', () => {
    expect(compareTo(char('a'), char('B'))).toBe(31);
    expect(compareTo(char('a'), null)).toBe(1);
    expect(() => compareTo(char('a'), 'a')).toThrow('Object must be of type Char.');
  });

  it('tells a tuple from a list, an array and a pair', () => {
    expect(isTuple([1, 'a'])).toBe(true);
    expect(isTuple([1, 'a'], 3)).toBe(false);
    expect(isTuple(reference([1, 2]), 2)).toBe(false);
    expect(isTuple(pair('k', 1), 2)).toBe(false);
    expect(isPair(pair('k', 1))).toBe(true);
    expect(isPair(['k', 1])).toBe(false);
  });

  it('unboxes a tuple item by item, and refuses one of other types', () => {
    const test = (held: unknown) => isTuple(held, 2) && isBoxOf(held[1], CHAR);
    const read = (held: unknown) => [(held as unknown[])[0], ((held as unknown[])[1] as Boxed).value];
    const name = 'System.ValueTuple`2[System.Int32,System.Char]';
    expect(unboxTuple([1, char('x')], test, name, false, read)).toEqual([1, 'x']);
    expect(unboxTuple(null, test, name, true, read)).toBeNull();
    expect(() => unboxTuple(null, test, name)).toThrow('Object reference not set to an instance of an object.');
    expect(() => unboxTuple([1, 'x'], test, name)).toThrow(
      `Unable to cast object of type 'System.ValueTuple\`2[System.Int32,System.String]' to type '${name}'.`,
    );
  });

  it('takes an item in no box where the value alone would be taken, and its box at its word', () => {
    expect([char('x'), 'x', 'xy', 1].map((item) => isItemOf(item, CHAR))).toEqual([true, true, false, false]);
    expect([box(0.5, SINGLE), 0.5, 'a', char('a')].map((item) => isItemOf(item, SINGLE))).toEqual([true, true, false, false]);
    const cool = box('cool', 'Tone', tone);
    expect([cool, 'cool', 'none', 1, box('small', 'Other', other), null].map((item) => isItemOf(item, 'Tone', tone))).toEqual([
      true,
      true,
      false,
      true,
      false,
      false,
    ]);
  });

  it('is asked by a cast to string whether it is a text', () => {
    expect(unbox('a', 'System.String', true)).toBe('a');
    expect(unbox(null, 'System.String', true)).toBeNull();
    for (const [value, type] of [[char('a'), CHAR], [box('cool', 'Tone', tone), 'Tone'], [1, 'System.Int32']] as const)
      expect(() => unbox(value, 'System.String', true)).toThrow(`Unable to cast object of type '${type}' to type 'System.String'.`);
  });

  it('leaves its box for a reader that knows no type, and a list keeps the boxes in it', () => {
    expect([char('a'), box('cool', 'Tone', tone), 'text', 3, null, undefined].map(unboxAny)).toEqual(['a', 'cool', 'text', 3, null, undefined]);
    expect(unboxAny(boxedAt([1, char('x')], 1))).toEqual([1, 'x']);
    const held = unboxAny(boxedAt(pair('k', char('x')), 1));
    expect(isPair(held)).toBe(true);
    expect(held.value).toBe('x');
    const list = [char('a'), box('cool', 'Tone', tone)];
    expect(unboxAny(list)).toBe(list);
    expect(unboxAny(reference(list))).toBe(list);
    expect(unboxAny(boxedAt([char('x'), list], 0))[1]).toBe(list);
    const nested = unboxAny(boxedAt([boxedAt([1, char('x')], 1), boxedAt(pair('k', boxedAt([char('y'), list], 0)), 1)], 0, 1));
    expect(nested[0]).toEqual([1, 'x']);
    expect(isPair(nested[1])).toBe(true);
    expect(nested[1].value).toEqual(['y', list]);
  });

  it('leaves its box for a dynamic where it is a char, alone and in a tuple, and a member and a float keep theirs', () => {
    const cool = box('cool', 'Tone', tone);
    const half = box(0.5, SINGLE);
    expect([char('a'), cool, half, 'text', 3, null, undefined].map(asDynamic)).toEqual(['a', cool, half, 'text', 3, null, undefined]);
    expect(asDynamic(boxedAt([1, char('x')], 1))).toEqual([1, 'x']);
    const list = [char('a')];
    expect(asDynamic(list)).toBe(list);
    const own = { type: 'System.Char' };
    expect(asDynamic(own)).toBe(own);
  });

  it('leaves in its box an item of a tuple that was an object before the tuple was boxed', () => {
    const back = unboxAny(boxedAt([char('a'), char('b')], 1));
    expect(back[0]).toBeInstanceOf(Boxed);
    expect(back[1]).toBe('b');
    const plain = [1, char('a')];
    expect(unboxAny(plain)).toBe(plain);
  });

  it('a sequence that went into a face with no type hands over each element in its box, each time it is walked', () => {
    const chars = ['a', 'b'];
    const inItsBox = (item: unknown) => char(item as string);
    expect(itemBoxOf(chars)).toBeUndefined();
    expect(boxingItems(chars, inItsBox)).toBe(chars);
    const walked = enumerable(chars, true) as Iterable<unknown>;
    for (let time = 0; time < 2; time++) expect([...walked].map((item) => isBoxOf(item, CHAR))).toEqual([true, true]);
    expect([...(enumerable(chars) as Iterable<unknown>)]).toEqual(['a', 'b']);
    expect(isBoxOf(itemOfAny(chars, 1), CHAR)).toBe(true);
    expect(setItemOfAny(chars, 1, char('c'))).toBeInstanceOf(Boxed);
    expect(chars).toEqual(['a', 'c']);
    const objects = [char('a'), 'a'];
    expect(isBoxOf(itemOfAny(objects, 0), CHAR)).toBe(true);
    setItemOfAny(objects, 1, char('b'));
    expect(objects[1]).toBeInstanceOf(Boxed);
    expect(boxingItems(null, inItsBox)).toBeNull();
    expect(boxingItems('ab', inItsBox)).toBe('ab');
  });

  it('hands a typed Equals of the app the value as it is, and compares a tuple out of its boxes', () => {
    const asked: unknown[] = [];
    class First {
      static $equatable = { 'System.IEquatable<T>|(int, char)': 'equalsTyped' };
      equalsTyped(other: unknown): boolean {
        asked.push(other);
        return true;
      }
    }
    const typed = equatableCall('System.IEquatable<T>|(int, char)');
    expect(typed(new First(), [1, 'a'])).toBe(true);
    expect(asked).toEqual([[1, 'a']]);
    expect(typed(boxedAt([1, char('a')], 1), [1, 'a'])).toBe(true);
    expect(typed([1, 'a'], [1, 'a'])).toBe(true);
    expect(typed(boxedAt([1, char('a')], 1), [1, 'b'])).toBe(false);
    expect(equatableCall('System.IEquatable<T>|char')(char('a'), 'a')).toBe(true);
  });
});
