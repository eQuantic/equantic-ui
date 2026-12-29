import { describe, expect, it } from 'vitest';
import { readNode } from './json-node';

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
