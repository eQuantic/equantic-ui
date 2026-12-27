/**
 * `ArgumentOutOfRangeException.ActualValue` answers the value the message states (#2676). The runtime's throws
 * wrote the message's last line by hand in twelve places, so a page read `Actual value was -1.` in the text
 * and null in the member. One module writes that line now, from the value the exception holds, and this
 * reads the runtime's source to refuse it anywhere else.
 */
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, sep } from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import { UploadPolicy } from '../shared/primitive-values';
import { BoxConstraints } from '../shared/value-types';
import { box, SINGLE } from './box';
import { INVARIANT_FORMAT, installCulture } from './culture';
import { format } from './format';
import { HashSet } from './hash-set';
import { SortedSet } from './sorted';
import { stringBuilder } from './string-builder';
import { split } from './string-split';
import { joinRange } from './string-statics';

/** What a refused call answers: its value, its parameter and the message's last line. */
function refused(run: () => unknown): unknown[] {
  try {
    run();
  } catch (error) {
    const kept = error as Error & { actualValue?: unknown; paramName?: unknown };
    return [kept.actualValue, kept.paramName, kept.message.split('\n')[1]];
  }
  return ['passed'];
}

/** Every TypeScript source under `dir`, specs left out. */
function sources(dir: string): string[] {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) return sources(path);
    return name.endsWith('.ts') && !name.endsWith('.spec.ts') ? [path] : [];
  });
}

describe('a refused value is answered by ActualValue', () => {
  afterEach(() => installCulture('', '', {}));

  it('by a collection, a file policy and a box of the vocabulary', () => {
    expect(refused(() => new SortedSet<number>([1]).copyTo([], -1))).toEqual([-1, 'index', 'Actual value was -1.']);
    expect(refused(() => new UploadPolicy('p', [], 0n))).toEqual([0n, 'maxSize', 'Actual value was 0.']);
    expect(refused(() => new BoxConstraints(-1.5))).toEqual([box(-1.5, SINGLE), 'minWidth', 'Actual value was -1.5.']);
  });

  it('holds a float with its type, so its text is the one the message states', () => {
    // -0.1f is not exact in binary: the bare number writes -0.10000000149011612.
    const [value, , line] = refused(() => new BoxConstraints(-0.1));
    expect(line).toBe('Actual value was -0.1.');
    expect(format(value, null)).toBe('-0.1');
    expect(value).toEqual(box(Math.fround(-0.1), SINGLE));
    const [largest] = refused(() => new BoxConstraints(0.3, 0.1));
    expect(format(largest, null)).toBe('0.1');
  });

  it('takes an int zero JavaScript computed as -0, which an int does not have', () => {
    const zero = Math.trunc((3 - 4) / 2);
    expect(Object.is(zero, -0)).toBe(true);
    expect(stringBuilder('abc').remove(zero, 1).toString()).toBe('bc');
    expect(joinRange(',', ['a', 'b'], zero, 2)).toBe('a,b');
    expect(split('a,b', ',', zero)).toEqual([]);
    const target: number[] = [0];
    new SortedSet<number>([7]).copyTo(target, zero);
    expect(target).toEqual([7]);
  });

  it('answers 0 for an int zero it refuses, as the message states, where JavaScript computed -0', () => {
    const zero = Math.trunc((3 - 4) / 2);
    const held = new HashSet<number>();
    held.add(1);
    expect(refused(() => held.trimExcess(zero))).toEqual([0, 'capacity', 'Actual value was 0.']);
    expect(refused(() => stringBuilder(0, zero))).toEqual([0, 'maxCapacity', 'Actual value was 0.']);
  });

  it('writes the value as the current culture writes it, its minus sign included', () => {
    // Swedish writes U+2212 and a decimal comma, where the hand-written text was JavaScript's.
    installCulture('sv-SE', 'sv-SE', {}, {
      ...INVARIANT_FORMAT,
      numberFormat: { ...INVARIANT_FORMAT.numberFormat, negativeSign: '\u2212', numberDecimalSeparator: ',' },
    });

    expect(refused(() => new SortedSet<number>([1]).copyTo([], -1))).toEqual([-1, 'index', 'Actual value was \u22121.']);
    expect(refused(() => new BoxConstraints(-1.5))).toEqual([
      box(-1.5, SINGLE),
      'minWidth',
      'Actual value was \u22121,5.',
    ]);
  });

  it('states the actual value in one module of the runtime and nowhere else', () => {
    const naming = sources('src')
      .filter((file) => /Actual value was/.test(readFileSync(file, 'utf8')))
      .map((file) => file.split(sep).join('/'));

    expect(naming, "throw the guards' refusedValue, whose ActualValue answers what the message states").toEqual([
      'src/utils/exceptions.ts',
    ]);
  });
});
