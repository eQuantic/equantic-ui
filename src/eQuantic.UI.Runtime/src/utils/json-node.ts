import { exception } from './exceptions';

/** The integers a cast reads out of a JSON number, by .NET's name of the type, and what each holds. */
const INTEGERS: Readonly<Record<string, readonly [least: number, most: number]>> = {
  SByte: [-0x80, 0x7f],
  Byte: [0, 0xff],
  Int16: [-0x8000, 0x7fff],
  UInt16: [0, 0xffff],
  Int32: [-0x80000000, 0x7fffffff],
  UInt32: [0, 0xffffffff],
};

/**
 * `(int)node`, a value read out of a `JsonNode`, which is the JSON itself here: .NET refuses one of another kind and a number the
 * type does not hold, where the cast alone would hand over whatever the JSON says. `type` is .NET's name of the type it is read as,
 * and `mayBeNull` says it is a `Nullable` or a text, which a null node answers with null. .NET refuses two more that nothing here
 * tells apart: a node made from a value of another C# type, and an integer the JSON writes as `3.0`.
 */
export function readNode(node: unknown, type: string, mayBeNull = false): unknown {
  if (node == null) {
    if (mayBeNull) return null;
    throw exception(
      'System.NullReferenceException',
      'Object reference not set to an instance of an object.',
    );
  }
  if (typeof node === 'object')
    throw exception('System.InvalidOperationException', "The node must be of type 'JsonValue'.");
  if (!holds(node, type)) {
    throw exception(
      'System.InvalidOperationException',
      `An element of type '${kindOf(node)}' cannot be converted to a 'System.${type}'.`,
    );
  }
  // No integer is a negative zero.
  return type in INTEGERS ? (node as number) + 0 : node;
}

function holds(value: unknown, type: string): boolean {
  switch (type) {
    case 'Boolean':
      return typeof value === 'boolean';
    case 'String':
      return typeof value === 'string';
    case 'Char':
      return typeof value === 'string' && value.length === 1;
    case 'Double':
      return typeof value === 'number';
    default: {
      const [least, most] = INTEGERS[type];
      return Number.isInteger(value) && (value as number) >= least && (value as number) <= most;
    }
  }
}

/** The kind `JsonElement.ValueKind` says a value is of, as .NET's message names it. */
function kindOf(value: unknown): string {
  if (typeof value === 'boolean') return value ? 'True' : 'False';
  return typeof value === 'string' ? 'String' : 'Number';
}
