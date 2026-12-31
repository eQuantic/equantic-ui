import { describe, expect, it } from 'vitest';
import { box, Boxed, unbox } from './box';
import { DateOnly, DateTime } from './datetime';
import { Decimal } from './decimal';
import type { Dictionary } from './dictionary';
import { equals } from './equals';
import { heldTypes, heldValue } from './held-value';
import { hydrate, type HydrationSpec } from './hydrate';
import { isAnonymous, isReference } from './marks';
import { plain } from './plain-text';
import { isPair, isTuple, unboxAny } from './tuples';

const mark = (name: string, value: unknown) => ({ $held: name, value });

describe('a value the server held as an object', () => {
  it('is itself where JSON says what it is', () => {
    for (const value of ['a', 1, 1.5, true, null, undefined]) expect(hydrate(value, 'held')).toBe(value);
  });

  it("is .NET's scalar by the name beside it", () => {
    expect(hydrate(mark('System.Int64', '9007199254740993'), 'held')).toBe(9007199254740993n);
    expect(hydrate(mark('System.Decimal', '1.50'), 'held')).toBeInstanceOf(Decimal);
    expect(hydrate(mark('System.DateOnly', '2026-12-31'), 'held')).toBeInstanceOf(DateOnly);
    expect(hydrate(mark('System.DateTime', '2026-12-31T10:00:00'), 'held')).toBeInstanceOf(DateTime);
    expect(hydrate(mark('System.Double', 'NaN'), 'held')).toBeNaN();
  });

  it('is in the box C# puts a float, a char and a Guid in', () => {
    const single = hydrate(mark('System.Single', 0.1), 'held');
    expect([single instanceof Boxed, unbox(single, 'System.Single')]).toEqual([true, Math.fround(0.1)]);
    expect(unbox(hydrate(mark('System.Char', 'x'), 'held'), 'System.Char')).toBe('x');
    expect(unbox(hydrate(mark('System.Guid', '0f8fad5b-d9cb-469f-a165-70867728950e'), 'held'), 'System.Guid')).toBe('0f8fad5b-d9cb-469f-a165-70867728950e');
    expect(unbox(hydrate(mark('System.Single', '-Infinity'), 'held'), 'System.Single')).toBe(-Infinity);
  });

  it('is a tuple, a pair, a list or an anonymous object of held values', () => {
    const tuple = hydrate(mark('()', [1, mark('System.Char', 'a'), mark('()', [mark('System.Int64', '2')])]), 'held') as unknown[];
    expect([isTuple(tuple), unboxAny(tuple)]).toEqual([true, [1, 'a', [2n]]]);
    const pair = hydrate(mark('(,)', ['a', mark('System.Int64', '2')]), 'held') as { key: unknown; value: unknown };
    expect([isPair(pair), pair.key, pair.value]).toEqual([true, 'a', 2n]);
    const list = hydrate(mark('[]', ['a', mark('System.Decimal', '1.5')]), 'held') as unknown[];
    expect([isReference(list), list[0], list[1] instanceof Decimal]).toEqual([true, 'a', true]);
    const anonymous = hydrate(mark('{}', { total: mark('System.Int64', '3') }), 'held') as { total: unknown };
    expect([isAnonymous(anonymous), anonymous.total]).toEqual([true, 3n]);
  });

  it('writes the text .NET writes for it', () => {
    const list = { ...mark('[]', ['a']), text: 'System.Collections.Generic.List`1[System.String]' };
    const anonymous = { ...mark('{}', { total: mark('System.Int64', '3'), rate: 0.5, none: null }), text: ['Total', 'Rate', 'None'] };
    heldTypes({ 'System.Collections.Generic.HashSet`1[System.String]': (value) => new Set(value as string[]) });
    const set = mark('System.Collections.Generic.HashSet`1[System.String]', ['a']);
    expect([list, anonymous, set].map((one) => plain(hydrate(one, 'held')))).toEqual([
      'System.Collections.Generic.List`1[System.String]',
      '{ Total = 3, Rate = 0.5, None =  }',
      'System.Collections.Generic.HashSet`1[System.String]',
    ]);
  });

  it('is of a type of the page by the table its module wrote', () => {
    class Row {
      constructor(readonly id: bigint) {}
    }
    expect(heldTypes({ 'Shop.Row': (value) => new Row(hydrate((value as { id: unknown }).id, 'long') as bigint) })).toEqual(['Shop.Row']);
    heldTypes({ 'Shop.Status': (value) => box(value, 'Shop.Status', { active: 1 } as never) });
    const row = hydrate(mark('Shop.Row', { id: '7' }), 'held');
    expect([row instanceof Row, (row as Row).id]).toEqual([true, 7n]);
    expect((hydrate(mark('Shop.Status', 'active'), 'held') as Boxed).type).toBe('Shop.Status');
  });

  it('is refused by a name no module of the page wrote, one every object answers to included', () => {
    for (const name of ['Shop.Other', 'constructor', '__proto__'])
      expect(() => heldValue(mark(name, {}))).toThrow(`The server held a '${name}' as an object, and no module of the page says how to build one.`);
  });

  it('is never built out of what a visitor typed', () => {
    const typed = { $held: 'System.Int64', value: '1' };
    expect(hydrate(mark('', typed), 'held')).toBe(typed);
    // Read again, as an entry that is loaded twice, it is that data still.
    expect(hydrate(hydrate(mark('', typed), 'held'), 'held')).toBe(typed);
    const bag = hydrate([['$held', 'System.Int64'], ['value', mark('', [typed])]], { dict: 'held' }) as Dictionary<string, unknown>;
    expect([bag.get('$held'), bag.get('value')]).toEqual(['System.Int64', [typed]]);
    expect(hydrate({ $held: 'System.Int64', value: '1' }, { members: {} } as HydrationSpec)).toEqual(typed);
    const members = hydrate(mark('{}', { $held: 'System.Int64', value: '1' }), 'held');
    expect([hydrate(members, 'held'), { ...(members as object) }]).toEqual([members, typed]);
  });

  it('is found by its value once it is built', () => {
    const [a, b] = [0, 1].map(() => hydrate(mark('()', [1, mark('System.Char', 'a')]), 'held'));
    expect(equals(a, b)).toBe(true);
  });
});
