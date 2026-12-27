/**
 * A struct's `$zero()` is an object of its own each time (#2837). A value that arrives from the server is built on the
 * zero of its type, whose members are then set (`utils/hydrate.ts`), so a zero that answered the static it equals made
 * `SizeValue.hug` whatever size the server sent, for every component of the page. Held over every twin the runtime
 * exports, so the next one cannot share its own.
 */
import { describe, expect, it } from 'vitest';
import { hydrate, type HydratableConstructor } from '../utils/hydrate';
import * as runtimeExports from './runtime-exports';

type Twin = HydratableConstructor & { $zero(): object };

/** Whether what the runtime exports is a twin whose zero is asked of nothing. */
const hasZero = (entry: [string, unknown]): entry is [string, Twin] => {
  const zero = typeof entry[1] === 'function' ? (entry[1] as unknown as Partial<Twin>).$zero : undefined;
  return typeof zero === 'function' && zero.length === 0;
};

const twins = Object.entries(runtimeExports as Record<string, unknown>).filter(hasZero);

/** The values a twin holds as statics (`SizeValue.hug`), each with what it says of itself now. */
const statics = (twin: Twin): string[] =>
  Object.entries(twin)
    .filter(([, value]) => value instanceof (twin as unknown as new (...args: never[]) => object))
    .map(([name, value]) => `${name}: ${JSON.stringify(value)}`);

describe('the zero of a vocabulary struct', () => {
  it('is read from the runtime', () => {
    expect(twins.map(([name]) => name)).toEqual(expect.arrayContaining(['SizeValue', 'VectorPaint', 'NetworkState', 'ServerConnection']));
  });

  it.each(twins)('%s: is a new object each time', (_, twin) => {
    expect(twin.$zero()).not.toBe(twin.$zero());
    expect(twin.$zero()).toStrictEqual(twin.$zero());
  });

  it.each(twins)('%s: a value revived from the wire writes no other', (_, twin) => {
    const before = statics(twin);
    const sent = JSON.parse(JSON.stringify(twin.$zero())) as Record<string, unknown>;
    // Every member the wire carries, set to what no member of a zero is.
    const changed = Object.fromEntries(Object.keys(sent).map((key) => [key, `sent ${key}`]));

    const [first, second] = [hydrate(changed, twin), hydrate({ ...sent }, twin)];

    expect(first).not.toBe(second);
    expect(statics(twin)).toEqual(before);
    expect(JSON.stringify(second)).toBe(JSON.stringify(twin.$zero()));
  });
});

describe('a record of the vocabulary', () => {
  it('writes its text once revived from the wire', () => {
    const { ServerTopicRefusal, TextRun } = runtimeExports;
    const revived = (value: object): string =>
      String(hydrate(JSON.parse(JSON.stringify(value)), value.constructor as unknown as HydratableConstructor));

    expect(revived(new TextRun('a', null, true))).toBe(
      'TextRun { Content = a, Color = , Mono = True, Weight = , Italic = False, StyleOverride = , Destination =  }',
    );
    expect(revived(new ServerTopicRefusal('room', 'denied'))).toBe('ServerTopicRefusal { Topic = room, Reason = Denied }');
  });
});

describe('WebContent', () => {
  it('is revived with the address or the markup it was sent with', () => {
    const { WebContent } = runtimeExports;
    const revived = hydrate(JSON.parse(JSON.stringify(WebContent.document('<p>a</p>'))), WebContent as unknown as Twin);

    expect(revived).toStrictEqual(WebContent.document('<p>a</p>'));
  });
});
