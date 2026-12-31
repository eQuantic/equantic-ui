/**
 * A `JsonNode` of System.Text.Json, which is the JSON itself here: an array, an object, a text, a number, a bool, and null for a null
 * (#3257). What .NET's node says and JSON does not is kept beside it: the type a value a page made one from had (#3330), and which
 * members the JSON itself holds, of all an object of JavaScript's answers to (#3331).
 */
import { exception } from './exceptions';
import { noSuchIndex } from './list-version';
import { held } from './marks';
import { TEXT } from './protocols';
import { double } from './real-text';
import { pair } from './tuples';
import type { Pair } from './dictionary';

/** The integers a cast reads out of a JSON number, by .NET's name of the type, and what each holds. */
const INTEGERS: Readonly<Record<string, readonly [least: number, most: number]>> = {
  SByte: [-0x80, 0x7f],
  Byte: [0, 0xff],
  Int16: [-0x8000, 0x7fff],
  UInt16: [0, 0xffff],
  Int32: [-0x80000000, 0x7fffffff],
  UInt32: [0, 0xffffffff],
};

/** A node of one value, where the value alone does not say it is one or what it was made from. */
class ValueNode {
  constructor(
    readonly value: unknown,
    /** .NET's name of the type the page made it from, or null for a value the JSON held. */
    readonly type: string | null,
  ) {}

  /** .NET compares two nodes by which node each is, and two of the JSON's own are told apart by their value alone. */
  equals(other: unknown): boolean {
    return this === other || (this.type === null && other instanceof ValueNode && other.type === null && this.value === other.value);
  }

  /** JSON's own text of the value, which no culture changes, and a text as it is. */
  toString(): string {
    return this.type === 'Double' ? double(this.value as number) : valueText(this.value);
  }

  [TEXT](): string {
    return this.toString();
  }

  /** The value a server reads, a number too long for one of JavaScript's in its own digits where the browser can write them. */
  toJSON(): unknown {
    if (this.type !== 'Int64' && this.type !== 'UInt64' && this.type !== 'Decimal') return this.value;
    const { rawJSON } = JSON as { rawJSON?: (text: string) => unknown };
    return rawJSON === undefined ? Number(this.toString()) : rawJSON(this.toString());
  }
}

/** `JsonNode node = 3`: the node made from a value, which is read back as the type it had and no other. A null makes none. */
export function nodeOf(value: unknown, type: string): unknown {
  return value == null ? null : new ValueNode(value, type);
}

/** A node on its way into `object`, where its static type no longer says that it writes JSON. */
export function heldNode(node: unknown): unknown {
  if (typeof node === 'object') return held(node, nodeText);
  return typeof node === 'string' ? node : new ValueNode(node, null);
}

/**
 * `(int)node`, a value read out of a `JsonNode`: .NET refuses one of another kind and a number the type does not hold, where the cast
 * alone would hand over whatever the JSON says, and a node made from a value of another type. `type` is .NET's name of the type it is
 * read as, and `mayBeNull` says it is a `Nullable` or a text, which a null node answers with null. .NET refuses one more that nothing
 * here tells apart: an integer the JSON writes as `3.0`.
 */
export function readNode(node: unknown, type: string, mayBeNull = false): unknown {
  if (node == null) {
    if (mayBeNull) return null;
    throw noObject();
  }
  if (node instanceof ValueNode && node.type !== null) {
    if (node.type === type) return node.value;
    throw refused(`A value of type 'System.${node.type}' cannot be converted to a 'System.${type}'.`);
  }
  const value = node instanceof ValueNode ? node.value : node;
  if (typeof value === 'object') throw refused("The node must be of type 'JsonValue'.");
  if (!holds(value, type)) throw refused(`An element of type '${kindOf(value)}' cannot be converted to a 'System.${type}'.`);
  // No integer is a negative zero.
  return type in INTEGERS ? (value as number) + 0 : value;
}

/** `node["name"]`, the member the JSON holds under the name, or null where it holds none, and `node[0]`, an item of an array or the
 * value of an object's member by its position. */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
export function nodeAt(node: unknown, key: string | number): any {
  const [holder, name] = placeOf(node, key);
  return Object.prototype.hasOwnProperty.call(holder, name) ? holder[name] : null;
}

/** `node["name"] = value`, whatever the name is: a plain assignment to `__proto__` changes what the object is and adds no member. */
export function setNode<T>(node: unknown, key: string | number, value: T): T {
  const [holder, name] = placeOf(node, key);
  Object.defineProperty(holder, name, { value, writable: true, enumerable: true, configurable: true });
  return value;
}

/** The members of a `JsonObject`, in the order the browser keeps them: a name that is a whole number comes before every other. */
export function nodeMembers(node: object): Pair<string, unknown>[] {
  return Object.entries(node).map(([name, value]) => pair(name, value));
}

/** The text .NET writes for a node: a text's own, the JSON of any other, an array's and an object's indented, and nothing for a null. */
export function nodeText(node: unknown): string {
  if (node == null) return '';
  if (typeof node === 'object') return node instanceof ValueNode ? node.toString() : json(node, '\n');
  return valueText(node);
}

/** A value's text in JSON: a whole number's digits, which a long's are too, and any other as a double writes it. */
function valueText(value: unknown): string {
  return typeof value === 'number' && (!Number.isInteger(value) || value === 0 || Math.abs(value) >= 1e21) ? double(value) : String(value);
}

/** The JSON of a node inside another, whose lines start with `line`. */
function json(node: unknown, line: string): string {
  if (node == null) return 'null';
  const value = node instanceof ValueNode ? node.value : node;
  if (typeof value === 'string') return quoted(value);
  if (node instanceof ValueNode || typeof node !== 'object') return nodeText(node);
  const inner = `${line}  `;
  const items = Array.isArray(node)
    ? node.map((item) => json(item, inner))
    : Object.entries(node).map(([name, member]) => `${quoted(name)}: ${json(member, inner)}`);
  const [open, close] = Array.isArray(node) ? '[]' : '{}';
  return open + (items.length === 0 ? '' : inner + items.join(`,${inner}`) + line) + close;
}

/** A text as JSON, with what .NET's writer escapes: every character out of ASCII, and what HTML reads. */
function quoted(text: string): string {
  const escaped = JSON.stringify(text)
    .slice(1, -1)
    .replace(/\\"|\\u[0-9a-f]{4}|[&'+<>`\u007f-\uffff]/g, (found) => {
      const code = found.length === 6 ? parseInt(found.slice(2), 16) : found.charCodeAt(found.length - 1);
      return `\\u${code.toString(16).toUpperCase().padStart(4, '0')}`;
    });
  return `"${escaped}"`;
}

/** The array or the object a key names a place of, and the place, or what .NET throws for a node that has none of the kind. */
function placeOf(node: unknown, key: string | number): [holder: Record<string | number, unknown>, name: string | number] {
  if (node == null) throw noObject();
  if (key == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'propertyName')");
  const isNamed = typeof key === 'string';
  const isArray = Array.isArray(node);
  if (typeof node !== 'object' || node instanceof ValueNode || (isNamed && isArray))
    throw refused(`The node must be of type '${isNamed ? 'JsonObject' : 'JsonArray, JsonObject'}'.`);
  const holder = node as Record<string | number, unknown>;
  if (isNamed) return [holder, key];
  const places = isArray ? node : Object.keys(node);
  if (!(key >= 0 && key < places.length))
    throw isArray
      ? noSuchIndex()
      : exception('System.ArgumentOutOfRangeException', "Specified argument was out of the range of valid values. (Parameter 'index')");
  return [holder, isArray ? key : (places[key] as string)];
}

function noObject(): Error {
  return exception('System.NullReferenceException', 'Object reference not set to an instance of an object.');
}

function refused(message: string): Error {
  return exception('System.InvalidOperationException', message);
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
