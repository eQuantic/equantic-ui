/**
 * What every hand-written twin of a vocabulary value type has beside its members: a hash by them, as `equals` compares
 * them, and the text .NET writes for the record it mirrors, `Point { X = 1, Y = 2.5 }` (#2838). A mirror file registers
 * its own twins with {@link valueTwins}, once each, under the C# name.
 */
import { text as enumText, type EnumShape } from '../utils/enums';
import { format, recordText, type Printed, type PrintedMember } from '../utils/format';
import { hashesByValue, type ValueTwin } from '../utils/hash';
import type { NumberKind } from '../utils/number-text';
import { printedKinds, printedMembers } from './record-text.generated';

/**
 * What a member's C# type says of its text that the value the browser holds does not: a number's kind, that a string is
 * text rather than an enum's member, a `[Flags]` enum's shape, the record a plain object is the data of, and the name of
 * a type whose text is its name (an array, a list, a delegate).
 */
export type PrintedAs = NumberKind | 'text' | EnumShape | { readonly data: string } | { readonly type: string };

/** The text of a value whose member's type says nothing more: a number is a float, and a string an enum's member, which
 * the browser holds with its first letter lowered. */
function byValue(value: unknown): string {
  if (typeof value === 'number') return format(value, null, undefined, undefined, 'single');
  return typeof value === 'string' ? raised(value) : format(value, null);
}

function raised(name: string): string {
  return name.charAt(0).toUpperCase() + name.slice(1);
}

function printed(as: PrintedAs | undefined): Printed | undefined {
  if (as === undefined) return byValue;
  if (typeof as === 'string') return as === 'text' ? undefined : as;
  if ('data' in as) return (value) => (value == null ? '' : twinText(value, as.data));
  if ('type' in as) return (value) => (value == null ? '' : as.type);
  return (value) => enumText(value, as);
}

/**
 * The text .NET writes for the vocabulary record called `name`. Its members are the twin's own, in the order the twin
 * declares them, which is C#'s; a record that prints a member it derives, or prints them in another order, lists every
 * one, since a getter is no key of the twin (`printedMembers`).
 */
export function twinText(value: object, name: string): string {
  const kinds = printedKinds[name];
  const members = printedMembers[name]?.split(' ') ?? Object.keys(value).map(raised);
  return recordText(
    value,
    name,
    members.map((member): PrintedMember => {
      const how = printed(kinds?.[member]);
      return how === undefined ? member : [member, how];
    }),
  );
}

/**
 * Registers the twins a mirror file declares, each under its C# name: they hash by their members (`hashesByValue`), and
 * write the record's text, except one that declares its own, as the C# record does. `ValueTwinHashTests` fails on a
 * value type's twin left out, and `VocabularyZeroAndTextConformanceTests` on a text that is not .NET's.
 */
export function valueTwins(types: Readonly<Record<string, ValueTwin>>): void {
  hashesByValue(...Object.values(types));
  for (const [name, type] of Object.entries(types)) {
    if (Object.prototype.hasOwnProperty.call(type.prototype, 'toString')) continue;
    Object.defineProperty(type.prototype, 'toString', {
      configurable: true,
      writable: true,
      value(this: object): string {
        return twinText(this, name);
      },
    });
  }
}
