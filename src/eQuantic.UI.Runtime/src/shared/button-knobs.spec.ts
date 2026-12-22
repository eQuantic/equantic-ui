import { describe, expect, it } from 'vitest';
import { UI$button } from './components/UI$button';
import { UI$checkbox } from './components/UI$checkbox';
import { UI$chip } from './components/UI$chip';
import { UI$iconButton } from './components/UI$iconButton';
import { UI$link } from './components/UI$link';
import { UI$pressable } from './components/UI$pressable';
import { UI$segmentedControl } from './components/UI$segmentedControl';
import { TreePlace } from './value-types';
import { Text } from './vocabulary';

// Every knob of a pressable, a link, the buttons and the toggles is a constructor parameter the factory mirrors, in the
// C# order (#2143). The transpiled factory hands them on by position to the twin, so a twin whose parameters stood in
// another order would set one knob from another's value. Most are booleans, so each is given alone and every one of the
// type is read back, with the defaults the C# constructor gives when none is passed. The node's key comes after them
// all (#2500).
describe('the buttons and the toggles take every knob through their factory', () => {
  const child = new Text('x');
  // Each boolean true alone, in the place its parameter has.
  const ofTwo: [boolean, boolean][] = [[true, false], [false, true]];
  const ofThree: [boolean, boolean, boolean][] = [[true, false, false], [false, true, false], [false, false, true]];
  const ofFour: [boolean, boolean, boolean, boolean][] = [
    [true, false, false, false],
    [false, true, false, false],
    [false, false, true, false],
    [false, false, false, true],
  ];

  it('a pressable takes its nine knobs in the C# order', () => {
    const place = new TreePlace(2, 3, 5);
    const flags = (node: ReturnType<typeof UI$pressable>) => [node.disabled, node.canRequestFocus, node.initialFocus, node.mixed];
    const item = UI$pressable(child, () => {}, 'Open', true, false, false, 'treeItem', true, false, false, place, 'row');

    expect(item.label).toBe('Open');
    expect([item.selected, item.expanded]).toEqual([true, false]);
    expect(item.role).toBe('treeItem');
    expect(item.treePlace).toBe(place);
    expect(item.key).toBe('row');

    expect(flags(UI$pressable(child))).toEqual([false, true, false, false]);
    expect(flags(UI$pressable(child, null, null, null, true))).toEqual([true, true, false, false]);
    expect(flags(UI$pressable(child, null, null, null, false, null, 'button', false))).toEqual([false, false, false, false]);
    expect(flags(UI$pressable(child, null, null, null, false, null, 'button', true, true))).toEqual([false, true, true, false]);
    expect(flags(UI$pressable(child, null, null, null, false, null, 'button', true, false, true))).toEqual([false, true, false, true]);

    const plain = UI$pressable(child);
    expect([plain.onPressed, plain.label, plain.selected, plain.expanded, plain.treePlace]).toEqual([null, null, null, null, null]);
    expect(plain.role).toBe('button');
  });

  it('a link takes its four knobs in the C# order', () => {
    const flags = (node: ReturnType<typeof UI$link>) => [node.current, node.opensBeside, node.keepsPosition];
    const link = UI$link('/docs', child, 'Docs', false, false, false, 'docs');

    expect([link.destination, link.label, link.key]).toEqual(['/docs', 'Docs', 'docs']);
    expect(UI$link('/docs', child).label).toBeNull();
    expect(flags(UI$link('/docs', child))).toEqual([false, false, false]);
    for (const given of ofThree) expect(flags(UI$link('/docs', child, null, ...given))).toEqual(given);
  });

  it('a button and an icon button take their knobs in the C# order', () => {
    const flags = (node: ReturnType<typeof UI$button>) => [node.disabled, node.expand, node.initialFocus, node.loading];
    expect(flags(UI$button(child))).toEqual([false, false, false, false]);
    for (const given of ofFour)
      expect(flags(UI$button(child, 'primary', 'medium', null, null, null, ...given))).toEqual(given);

    const look = (node: ReturnType<typeof UI$iconButton>) => [node.disabled, node.selected];
    expect(look(UI$iconButton(child, 'Like'))).toEqual([false, false]);
    for (const given of ofTwo)
      expect(look(UI$iconButton(child, 'Like', 'standard', 'medium', null, null, null, ...given))).toEqual(given);
  });

  it('a checkbox, a chip and a segmented control take their knobs in the C# order', () => {
    const flags = (node: ReturnType<typeof UI$checkbox>) => [node.disabled, node.label, node.error, node.indeterminate];
    expect(flags(UI$checkbox(true))).toEqual([false, null, false, false]);
    expect(flags(UI$checkbox(true, null, null, null, true))).toEqual([true, null, false, false]);
    expect(flags(UI$checkbox(true, null, null, null, false, 'I accept', true))).toEqual([false, 'I accept', true, false]);
    expect(flags(UI$checkbox(true, null, null, null, false, null, false, true))).toEqual([false, null, false, true]);

    expect(UI$chip(child).variant).toBe('secondary');
    expect(UI$chip(child, 'tag', false, null, null, null, null, 'success').variant).toBe('success');

    const look = (node: ReturnType<typeof UI$segmentedControl>) => [node.stretch, node.size, node.disabled];
    expect(look(UI$segmentedControl(['a', 'b'], 0))).toEqual([true, 'medium', false]);
    expect(look(UI$segmentedControl(['a', 'b'], 0, null, null, null, false, 'small'))).toEqual([false, 'small', false]);
    expect(look(UI$segmentedControl(['a', 'b'], 0, null, null, null, true, 'medium', true))).toEqual([true, 'medium', true]);
  });
});
