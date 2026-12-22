import { describe, expect, it } from 'vitest';
import { UI$anchored } from './components/UI$anchored';
import { UI$banner } from './components/UI$banner';
import { UI$drawer } from './components/UI$drawer';
import { UI$overlay } from './components/UI$overlay';
import { UI$popover } from './components/UI$popover';
import { UI$tooltip } from './components/UI$tooltip';
import { Button } from './components/Button';
import { BoxStyle, Text, TransitionSpec, VisualNode } from './vocabulary';
import { Point, Space } from './value-types';

/**
 * Every knob of an anchored panel, an overlay, a popover, a tooltip, a banner and a drawer is a constructor argument
 * the factory mirrors, in the C# order (#2140, #2141). The transpiled factory hands them on by position, so a twin
 * whose parameters stood in another order would set one knob from another's value, and two of the same type would
 * swap with no error: each knob here gets a value no other one has, and each is read back from the node.
 */
describe('panels and overlays take every knob through their factory', () => {
  const node = (words: string) => new Text(words, 'bodyM') as unknown as VisualNode;

  it("an anchored panel's twelve knobs reach the node, each from its own argument", () => {
    const dismiss = () => {};
    const at = new Point(3, 5);
    const scrim = new BoxStyle({});
    const motion = new TransitionSpec(1, 120);
    const anchored = UI$anchored(
      node('anchor'),
      node('panel'),
      'topEnd',
      at,
      Space.fromFloat(9),
      true,
      dismiss,
      true,
      false,
      'menu',
      3,
      true,
      scrim,
      motion,
    );

    expect(anchored.placement).toBe('topEnd');
    expect(anchored.at).toBe(at);
    expect(anchored.gap).toEqual(Space.fromFloat(9));
    expect(anchored.open).toBe(true);
    expect(anchored.onDismiss).toBe(dismiss);
    expect(anchored.matchAnchorWidth).toBe(true);
    expect(anchored.openOnHover).toBe(false);
    expect(anchored.panelRole).toBe('menu');
    expect(anchored.activeIndex).toBe(3);
    expect(anchored.describesAnchor).toBe(true);
    expect(anchored.scrimStyle).toBe(scrim);
    expect(anchored.motion).toBe(motion);

    // And the other booleans, so a swap between any two of them is seen.
    const hover = UI$anchored(node('anchor'), node('panel'), 'bottomStart', null, Space.fromFloat(4), false, null, false, true);
    expect(hover.openOnHover).toBe(true);
    expect(hover.matchAnchorWidth).toBe(false);
    expect(hover.open).toBe(false);
  });

  it('an anchored panel left at its defaults is the one an initializer used to start from', () => {
    const anchored = UI$anchored(node('anchor'), node('panel'));

    expect(anchored.placement).toBe('bottomStart');
    expect(anchored.at).toBeNull();
    expect(anchored.gap).toEqual(Space.fromFloat(4));
    expect(anchored.open).toBe(false);
    expect(anchored.panelRole).toBe('none');
    expect(anchored.activeIndex).toBe(-1);
    expect(anchored.describesAnchor).toBe(false);
  });

  it("an overlay's five knobs reach the node, and its defaults are a modal, open layer", () => {
    const motion = new TransitionSpec(1, 200);
    const layer = UI$overlay(node('sheet'), false, 'Filters', true, false, motion);

    expect(layer.modal).toBe(false);
    expect(layer.label).toBe('Filters');
    expect(layer.alert).toBe(true);
    expect(layer.open).toBe(false);
    expect(layer.motion).toBe(motion);

    const plain = UI$overlay(node('sheet'));
    expect(plain.modal).toBe(true);
    expect(plain.label).toBeNull();
    expect(plain.alert).toBe(false);
    expect(plain.open).toBe(true);
  });

  it("a popover's and a tooltip's placement, a banner's actions and dismiss, and a drawer's edge and width", () => {
    expect(UI$popover(node('trigger'), node('content'), true, null, null, 'topCenter').placement).toBe('topCenter');
    expect(UI$popover(node('trigger'), node('content'), true).placement).toBe('bottomStart');
    expect(UI$tooltip(node('child'), node('message'), null, 'bottomCenter').placement).toBe('bottomCenter');
    expect(UI$tooltip(node('child'), node('message')).placement).toBe('topCenter');

    const retry = new Button(node('Retry'));
    const later = new Button(node('Later'));
    const hide = () => {};
    const banner = UI$banner('warning', node('Offline'), null, null, retry, later, hide);
    expect(banner.primaryAction).toBe(retry);
    expect(banner.secondaryAction).toBe(later);
    expect(banner.onDismiss).toBe(hide);

    const drawer = UI$drawer(node('content'), true, null, null, 'end', 280);
    expect(drawer.edge).toBe('end');
    expect(drawer.width).toBe(280);
    const start = UI$drawer(node('content'), true);
    expect(start.edge).toBe('start');
    expect(start.width).toBe(320);
  });
});
