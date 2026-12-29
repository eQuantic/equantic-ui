import { describe, expect, it } from 'vitest';
import { dictionaryOf, removeValue, tryGetValue, valueOrDefault } from './app-dictionary';
import { add, count, remove } from './collections';
import { dictionary } from './dictionary';
import { mapGet, mapSet } from './overflow';

/** The twin of a class of the app's that is an `IDictionary<string, int>`, which says what it was asked. */
class Stock {
  static $interfaces = [
    'System.Collections.Generic.ICollection`1',
    'System.Collections.Generic.IDictionary`2',
  ];
  asked: string[] = [];
  count = 42;
  keys = ['a'];
  values = [7];
  containsKey(key: string): boolean {
    this.asked.push(`has ${key}`);
    return key === 'a';
  }
  tryGetValue(key: string, value: { v: number }): boolean {
    this.asked.push(`try ${key}`);
    value.v = key === 'a' ? 7 : -1;
    return key === 'a';
  }
  item(key: string | null): number {
    this.asked.push(`item ${key}`);
    return 7;
  }
  setItem(key: string, value: number): void {
    this.asked.push(`set ${key} ${value}`);
  }
  add(key: string, value: number): void {
    this.asked.push(`add ${key} ${value}`);
  }
  remove(key: string): boolean {
    this.asked.push(`remove ${key}`);
    return true;
  }
  clear(): void {
    this.asked.push('clear');
  }
}

// Every answer below was measured on .NET 10; the conformance suite runs the same calls on both sides.
describe('a dictionary behind an interface (#3288)', () => {
  it("is itself where it is the runtime's, a null included", () => {
    const own = dictionary<string, number>();
    expect(dictionaryOf(own)).toBe(own);
    expect(dictionaryOf(null)).toBeNull();
  });

  it("asks an app's by the members C# calls, a null key included", () => {
    const stock = new Stock();
    const asked = dictionaryOf(stock);
    expect(mapGet(asked, null)).toBe(7);
    expect(mapSet(asked, 'b', 2)).toBe(2);
    expect([asked.has('z'), asked.tryAdd('a', 1), asked.tryAdd('z', 1), asked.delete('a')]).toEqual(
      [false, false, true, true],
    );
    expect([count(stock), asked.keys(), asked.values()]).toEqual([42, ['a'], [7]]);
    asked.add('c', 3);
    asked.clear();
    expect(stock.asked).toEqual([
      'item null',
      'set b 2',
      'has z',
      'has a',
      'has z',
      'add z 1',
      'remove a',
      'add c 3',
      'clear',
    ]);
  });

  it('hands a pair to the member that takes one, which stands beside the one that takes a key', () => {
    const asked: string[] = [];
    const stock = {
      add: () => asked.push('key'),
      add$pair: () => asked.push('pair'),
      remove: () => false,
      remove$pair: () => true,
    };
    add(stock, ['a', 1]);
    expect([asked, remove(stock, ['a', 1])]).toEqual([['pair'], true]);
  });

  it("leaves in the variable what the app's TryGetValue writes, a miss included", () => {
    const value = { v: 0 };
    expect(tryGetValue(dictionaryOf(new Stock()), 'z', value, 0)).toBe(false);
    expect(value.v).toBe(-1);
    expect(valueOrDefault(dictionaryOf(new Stock()), 'z', 5)).toBe(5);
    expect(removeValue(dictionaryOf(new Stock()), 'z', value, 0)).toBe(false);
    expect(value.v).toBe(0);
  });

  it("writes the default of a key the runtime's has not, and removes what it found", () => {
    const own = dictionary<string, number>().add('a', 7);
    const value = { v: 1 };
    expect(tryGetValue(own, 'z', value, 0)).toBe(false);
    expect(value.v).toBe(0);
    expect([valueOrDefault(own, 'a', 5), valueOrDefault(own, 'z', 5)]).toEqual([7, 5]);
    expect([removeValue(own, 'a', value, 0), value.v, own.size]).toEqual([true, 7, 0]);
  });
});
