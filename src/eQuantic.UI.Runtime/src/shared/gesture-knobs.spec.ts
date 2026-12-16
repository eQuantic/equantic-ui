import { describe, expect, it } from 'vitest';
import { Adjustable, Draggable, RangeValue, Text } from './vocabulary';

// The twins of the C# `Draggable` and `Adjustable` take every knob as a constructor parameter, in the C# order, as the
// factory mirrors it (#2149): the transpiled call hands them on by position, so each knob gets a value no other one
// has, and each is read back, with the defaults the C# constructor gives when none is passed.
describe('the gesture nodes take every knob by position', () => {
  const child = new Text('x');

  it('a draggable takes its seven knobs in the C# order', () => {
    const moved = (_offset: number) => {};
    const drag = new Draggable(child, null, 'horizontal', -96, 48, -12, moved, true, false);

    expect(drag.axis).toBe('horizontal');
    expect([drag.min, drag.max, drag.restOffset]).toEqual([-96, 48, -12]);
    expect(drag.onMoved).toBe(moved);
    expect([drag.normalized, drag.follows]).toEqual([true, false]);

    const plain = new Draggable(child);
    expect(plain.axis).toBe('vertical');
    expect([plain.min, plain.max, plain.restOffset]).toEqual([0, 0, 0]);
    expect(plain.onMoved).toBeNull();
    expect([plain.normalized, plain.follows]).toEqual([false, true]);
  });

  it('an adjustable takes its five knobs in the C# order', () => {
    const value = new RangeValue(3, 0, 10);
    const adjustable = new Adjustable(child, () => {}, value, 'separator', 'three', 'vertical', 'Volume');

    expect(adjustable.value).toBe(value);
    expect(adjustable.role).toBe('separator');
    expect(adjustable.valueText).toBe('three');
    expect(adjustable.axis).toBe('vertical');
    expect(adjustable.label).toBe('Volume');

    const plain = new Adjustable(child, () => {});
    expect(plain.value).toBeNull();
    expect(plain.role).toBe('slider');
    expect(plain.valueText).toBeNull();
    expect(plain.axis).toBe('horizontal');
    expect(plain.label).toBe('');
  });
});
