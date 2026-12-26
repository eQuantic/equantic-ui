import { describe, expect, it } from 'vitest';

import { adoptMember } from './adopt-member';

describe('adoptMember', () => {
  it("writes through an accessor of the instance's own, so a function that shares it reads the value", () => {
    // What eqc writes for a parameter an initializer's lambda and a member both use, over a base.
    let count = 1;
    const value = { read: () => count };
    Object.defineProperty(value, 'count', {
      get: () => count,
      set: (next: number) => (count = next),
      enumerable: true,
      configurable: true,
    });

    adoptMember(value, 'count', 7);

    expect(value.read()).toBe(7);
    expect((value as unknown as { count: number }).count).toBe(7);
  });

  it("writes a plain member of the instance's own", () => {
    const value = { count: 1 };
    adoptMember(value, 'count', 7);
    expect(value).toEqual({ count: 7 });
  });

  it('skips a member the class derives, and one the instance does', () => {
    class Rect {
      get right(): number {
        return 3;
      }
    }
    const value = new Rect();
    Object.defineProperty(value, 'left', { get: () => 1, configurable: true });
    adoptMember(value, 'right', 9);
    adoptMember(value, 'left', 9);
    expect(value.right).toBe(3);
    expect((value as unknown as { left: number }).left).toBe(1);
  });

  it('defines a key named __proto__ as a member', () => {
    const value: object = {};
    adoptMember(value, '__proto__', { polluted: true });
    expect(Object.getPrototypeOf(value)).toBe(Object.prototype);
    expect(Object.prototype.hasOwnProperty.call(value, '__proto__')).toBe(true);
  });
});
