import { describe, expect, it } from 'vitest';
import { box, Boxed, compareTo, hasFlag, isBoxOf, isDefined, name, SINGLE, unbox, unboxed, unboxEnum, unboxTo, values } from './box';
import { castTo } from './reference-cast';
import { Decimal, decConvert } from './decimal';
import { equals, equalsInstance } from './equals';
import { format } from './format';
import { hash } from './hash';
import { equatableCall, sameGeneric, sameKey } from './key-equality';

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
