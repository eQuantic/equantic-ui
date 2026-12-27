/**
 * What an unboxing asks of a value the browser holds as it is, outside a box (`utils/box.ts` asks a box first):
 * whether it can be a boxed value of the target type (#2488). C# refuses an unboxing to any type but the boxed
 * value's own, and the twin handed the value on as it was, so `(int)o` over a string carried the string into code
 * C# had promised an int.
 *
 * The answer is what the value itself shows. An int is a number with no fraction, inside the int's range, and a
 * narrower integer inside its own; a long and a ulong are BigInts inside theirs; a double and a float are numbers; a
 * char is a string of one code unit; a bool is a boolean. What the browser holds alike is not told apart, as the
 * wiki states: an int and a double of one value are one number, and a char and a string of one character one
 * string, so `(double)o` over a boxed int is not refused. A float is boxed with its type (`utils/box.ts`), and one
 * boxed through a type parameter or an interface is the plain number underneath, which a float takes.
 */

import { typeOf } from './protocols';

/** The range of each integer the browser holds as a number. */
const NUMBERS: Readonly<Record<string, readonly [number, number]>> = {
  'System.SByte': [-128, 127],
  'System.Byte': [0, 255],
  'System.Int16': [-32768, 32767],
  'System.UInt16': [0, 65535],
  'System.Int32': [-2147483648, 2147483647],
  'System.UInt32': [0, 4294967295],
};

/** The range of each integer the browser holds as a BigInt. */
const BIGINTS: Readonly<Record<string, readonly [bigint, bigint]>> = {
  'System.Int64': [-(2n ** 63n), 2n ** 63n - 1n],
  'System.UInt64': [0n, 2n ** 64n - 1n],
};

/**
 * Whether `value`, held outside a box, can be a boxed value of the primitive `type` (its .NET full name): true for
 * a type this module does not know, whose own unboxing decides.
 */
export function holds(value: unknown, type: string): boolean {
  const numbers = NUMBERS[type];
  if (numbers !== undefined)
    return typeof value === 'number' && Number.isInteger(value) && value >= numbers[0] && value <= numbers[1];
  const bigints = BIGINTS[type];
  if (bigints !== undefined) return typeof value === 'bigint' && value >= bigints[0] && value <= bigints[1];
  switch (type) {
    case 'System.Double':
    case 'System.Single':
      return typeof value === 'number';
    case 'System.Char':
      return typeof value === 'string' && value.length === 1;
    case 'System.Boolean':
      return typeof value === 'boolean';
    case 'System.Decimal':
      return typeOf(value) === type;
    // A string is a class, and its cast asks the same: the browser holds one as its own kind of value (#3050).
    case 'System.String':
      return typeof value === 'string';
    default:
      return true;
  }
}

/** The .NET type a value held outside a box reads as, for the words of a refusal. */
export function heldType(value: unknown): string {
  switch (typeof value) {
    case 'string':
      return 'System.String';
    case 'boolean':
      return 'System.Boolean';
    case 'bigint':
      return 'System.Int64';
    case 'number':
      return Number.isInteger(value) ? 'System.Int32' : 'System.Double';
    default: {
      const said = typeOf(value);
      if (said !== undefined) return said;
      const name = (value as { constructor?: { name?: string } } | null)?.constructor?.name;
      return name !== undefined && name !== 'Object' ? name : 'System.Object';
    }
  }
}
