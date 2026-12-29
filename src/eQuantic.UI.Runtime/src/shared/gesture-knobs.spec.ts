import { describe, expect, it } from 'vitest';
import { UI$adjustable } from './components/UI$adjustable';
import { UI$draggable } from './components/UI$draggable';
import { UI$stepper } from './components/UI$stepper';
import { RangeValue, Text } from './vocabulary';

// Every knob of a draggable, an adjustable and a stepper is a constructor parameter the factory mirrors, in the C#
// order (#2144, #2149). The transpiled factory hands them on by position to the twin, so a twin whose parameters stood
// in another order would set one knob from another's value: each knob here gets a value no other one has, and each is
// read back from the node, with the defaults the C# constructor gives when none is passed. The node's key comes after
// them all (#2500).
describe('the gesture nodes and the stepper take every knob through their factory', () => {
  const child = new Text('x');

  it('a draggable takes its seven knobs in the C# order', () => {
    const moved = (_offset: number) => {};
    const drag = UI$draggable(child, null, 'horizontal', -96, 48, -12, moved, true, false, 'sheet');

    expect(drag.axis).toBe('horizontal');
    expect([drag.min, drag.max, drag.restOffset]).toEqual([-96, 48, -12]);
    expect(drag.onMoved).toBe(moved);
    expect([drag.normalized, drag.follows]).toEqual([true, false]);
    expect(drag.key).toBe('sheet');

    const plain = UI$draggable(child);
    expect(plain.axis).toBe('vertical');
    expect([plain.min, plain.max, plain.restOffset]).toEqual([0, 0, 0]);
    expect(plain.onMoved).toBeNull();
    expect([plain.normalized, plain.follows]).toEqual([false, true]);
  });

  it('an adjustable takes its five knobs in the C# order', () => {
    const value = new RangeValue(3, 0, 10);
    const adjustable = UI$adjustable(child, () => {}, value, 'separator', 'three', 'vertical', 'Volume', 'volume');

    expect(adjustable.value).toBe(value);
    expect(adjustable.role).toBe('separator');
    expect(adjustable.valueText).toBe('three');
    expect(adjustable.axis).toBe('vertical');
    expect(adjustable.label).toBe('Volume');
    expect(adjustable.key).toBe('volume');

    const plain = UI$adjustable(child, () => {});
    expect(plain.value).toBeNull();
    expect(plain.role).toBe('slider');
    expect(plain.valueText).toBeNull();
    expect(plain.axis).toBe('horizontal');
    expect(plain.label).toBe('');
  });

  it('a stepper takes its seven knobs in the C# order', () => {
    const stepper = UI$stepper(5, null, null, 2, 9, 3, 'small', true, 'GB', 'Disk', 'disk');

    expect([stepper.min, stepper.max, stepper.step]).toEqual([2, 9, 3]);
    expect(stepper.size).toBe('small');
    expect(stepper.disabled).toBe(true);
    expect([stepper.suffix, stepper.label]).toEqual(['GB', 'Disk']);
    expect(stepper.key).toBe('disk');

    const plain = UI$stepper(5);
    expect([plain.min, plain.max, plain.step]).toEqual([-2147483648, 2147483647, 1]);
    expect(plain.size).toBeNull(); // the theme says the default size (#2570)
    expect(plain.disabled).toBe(false);
    expect([plain.suffix, plain.label]).toEqual(['', '']);
  });
});
