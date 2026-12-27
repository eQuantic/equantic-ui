import { describe, expect, it } from 'vitest';
import { NavItem } from './components/NavItem';
import { SheetController } from './components/SheetController';
import { SpreadsheetsUI$statusBar } from './components/SpreadsheetsUI$statusBar';
import { UI$cultureSwitcher } from './components/UI$cultureSwitcher';
import { UI$navigationRail } from './components/UI$navigationRail';
import { UI$webFrame } from './components/UI$webFrame';
import { CornerRadii, FramePost, SizeValue, WebContent } from './value-types';
import { Text } from './vocabulary';

// Every knob of a navigation rail, a language switch, a sheet's status bar and a web frame is a constructor parameter
// the factory mirrors, in the C# order (#2148, #2349). The transpiled factory hands them on by position to the twin, so
// a twin whose parameters stood in another order would set one knob from another's value: each knob here gets a value no
// other one has, and each is read back from the node, with the defaults the C# constructor gives when none is passed.
// The node's key comes after them all (#2500).
describe('the app chrome takes every knob through its factory', () => {
  it('a navigation rail takes where its destinations sit', () => {
    const items = ['A', 'B', 'C'].map((name) => new NavItem(new Text('·'), name));
    const leading = new Text('x');
    const rail = UI$navigationRail(items, 1, null, null, null, leading, 'center', 'rail');

    expect(rail.leading).toBe(leading);
    expect(rail.alignment).toBe('center');
    expect(rail.key).toBe('rail');

    expect(UI$navigationRail(items, 1).alignment).toBe('start');
  });

  it('a language switch takes its size, its shape and who it tells', () => {
    const icon = new Text('x');
    const told = (_name: string) => {};
    const chosen = UI$cultureSwitcher([], null, icon, 'large', 'menu', told, 'language');

    expect(chosen.icon).toBe(icon);
    expect([chosen.size, chosen.shape]).toEqual(['large', 'menu']);
    expect(chosen.onChanged).toBe(told);
    expect(chosen.key).toBe('language');

    const plain = UI$cultureSwitcher([]);
    expect([plain.size, plain.shape]).toEqual(['small', 'auto']);
    expect(plain.onChanged).toBeNull();
  });

  it("a sheet's status bar takes its width", () => {
    const sheet = new SheetController(4, 4);

    const bar = SpreadsheetsUI$statusBar(sheet, SizeValue.fixed(320), 'status');
    expect(bar.width).toEqual(SizeValue.fixed(320));
    expect(bar.key).toBe('status');

    expect(SpreadsheetsUI$statusBar(sheet).width).toEqual(SizeValue.fill);
  });

  it('a web frame takes its six knobs in the C# order', () => {
    const page = WebContent.url('/embed');
    const heard = () => {};
    const post = new FramePost(1, 'refresh', '');
    const radius = new CornerRadii(8);
    const frame = UI$webFrame(
      page,
      'Embed',
      3,
      radius,
      heard,
      post,
      SizeValue.fixed(390),
      SizeValue.hug,
      'embed',
    );

    expect(frame.sandbox).toBe(3);
    expect(frame.cornerRadius).toBe(radius);
    expect(frame.onMessage).toBe(heard);
    expect(frame.post).toBe(post);
    expect(frame.width).toEqual(SizeValue.fixed(390));
    expect(frame.height).toEqual(SizeValue.hug);
    expect(frame.key).toBe('embed');

    const plain = UI$webFrame(page, 'Embed');
    expect(plain.sandbox).toBe(1);
    expect(plain.cornerRadius.isZero).toBe(true);
    expect([plain.onMessage, plain.post]).toEqual([null, null]);
    expect([plain.width, plain.height]).toEqual([SizeValue.fill, SizeValue.fill]);
  });
});
