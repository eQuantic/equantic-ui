import { describe, expect, it } from 'vitest';
import { double } from './real-text';
import { Decimal } from './decimal';
import { heldNode, nodeAt, nodeMembers, nodeOf, nodeText, readNode, setNode } from './json-node';

describe('a value read out of a JsonNode', () => {
  it.each([
    [true, 'Boolean'],
    [255, 'Byte'],
    [-128, 'SByte'],
    [-32768, 'Int16'],
    [65535, 'UInt16'],
    [-2147483648, 'Int32'],
    [4294967295, 'UInt32'],
    [0.1, 'Double'],
    ['k', 'Char'],
    ['tea', 'String'],
  ])('is the JSON itself where %s is a %s', (value, type) => {
    expect(readNode(value, type)).toBe(value);
  });

  it.each([
    [256, 'Byte', 'Number'],
    [-1, 'UInt32', 'Number'],
    [2147483648, 'Int32', 'Number'],
    [3.5, 'Int32', 'Number'],
    ['3', 'Int32', 'String'],
    [1, 'Boolean', 'Number'],
    [true, 'String', 'True'],
    [false, 'Double', 'False'],
    ['tea', 'Char', 'String'],
  ])('is refused where %s is no %s', (value, type, kind) => {
    expect(() => readNode(value, type)).toThrow(
      `An element of type '${kind}' cannot be converted to a 'System.${type}'.`,
    );
  });

  it('is a zero with no sign as an integer, and keeps its sign as a double', () => {
    expect(Object.is(readNode(-0, 'Int32'), 0)).toBe(true);
    expect(Object.is(readNode(-0, 'Double'), -0)).toBe(true);
  });

  it('is refused of an object and of an array', () => {
    for (const node of [{ a: 1 }, [1]])
      expect(() => readNode(node, 'Int32', true)).toThrow("The node must be of type 'JsonValue'.");
  });

  it('answers null for no node where the type may hold one, and throws where it may not', () => {
    expect(readNode(undefined, 'Int32', true)).toBeNull();
    expect(() => readNode(null, 'Int32')).toThrow(
      'Object reference not set to an instance of an object.',
    );
  });
});

describe('a node a page makes from a value', () => {
  it('is read as the type it was made from, and as no other', () => {
    expect(readNode(nodeOf(3, 'Int32'), 'Int32')).toBe(3);
    expect(() => readNode(nodeOf(3, 'Int32'), 'Double')).toThrow("A value of type 'System.Int32' cannot be converted to a 'System.Double'.");
    expect(nodeOf(null, 'Int32')).toBeNull();
  });

  it('is one node, whatever another holds', () => {
    const made = nodeOf(3, 'Int32') as { equals(other: unknown): boolean };
    expect(made.equals(made)).toBe(true);
    expect(made.equals(nodeOf(3, 'Int32'))).toBe(false);
  });

  it('reaches the server as its value, a long and a decimal as numbers', () => {
    const sent = JSON.stringify({ a: nodeOf(3, 'Int32'), b: nodeOf(9007199254740991n, 'Int64'), c: nodeOf(Decimal.from('2.50'), 'Decimal'), d: nodeOf('x', 'String') });
    expect(JSON.parse(sent)).toEqual({ a: 3, b: 9007199254740991, c: 2.5, d: 'x' });
  });
});

describe('a member of a JSON node', () => {
  it.each(['toString', 'constructor', '__proto__', 'hasOwnProperty'])('is none where the JSON holds no %s', (name) => {
    expect(nodeAt({}, name)).toBeNull();
    expect(nodeAt(JSON.parse(`{"${name}":1}`), name)).toBe(1);
  });

  it('is added under any name, and answers what was written', () => {
    const node = {};
    expect(setNode(node, '__proto__', 5)).toBe(5);
    expect(Object.getPrototypeOf(node)).toBe(Object.prototype);
    expect(JSON.stringify(node)).toBe('{"__proto__":5}');
    expect(nodeMembers(node).map(([name, value]) => [name, value])).toEqual([['__proto__', 5]]);
  });
});

describe('the text of a JSON node', () => {
  it('is the JSON, with what .NET escapes', () => {
    expect(nodeText(JSON.parse('["\\u2028\\u007f\\u0001\\t\\n\\"\\\\/`+\'<>&=€😀"]'))).toBe(
      '[\n  "\\u2028\\u007F\\u0001\\t\\n\\u0022\\\\/\\u0060\\u002B\\u0027\\u003C\\u003E\\u0026=\\u20AC\\uD83D\\uDE00"\n]',
    );
  });

  it('is a number as a double writes it, and a whole number by its digits', () => {
    expect([1e21, -0, 0.00001, 10000000000000000].map(nodeText)).toEqual([double(1e21), '-0', '1E-05', '10000000000000000']);
  });

  it('is still its own once it is held as an object', () => {
    expect([true, 0.5, 'tea', null].map((node) => (node === null ? heldNode(node) : String(heldNode(node))))).toEqual(['true', '0.5', 'tea', null]);
  });
});
