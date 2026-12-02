/** Wave-1 write-once components: real eqc output executing against the runtime (spec pins). */

import { effectiveStyle } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import { Badge } from './components/Badge';
import { Chip } from './components/Chip';
import { Divider } from './components/Divider';
import { ProgressBar } from './components/ProgressBar';
import { VisualNode } from './vocabulary';

describe('wave-1 transpiled components (real eqc output)', () => {
  it('Badge clamps past max and uses the Destructive pair', () => {
    const node = new Badge(120).render();
    expect(effectiveStyle(node)).toContain('height: 16px');
    expect(effectiveStyle(node)).toContain('background-color: light-dark(#b42318, #ff958c)');
    expect(node.children[0].children[0].children[0].textContent).toBe('99+');
  });

  it('Divider renders the 1dp Border hairline', () => {
    const node = new Divider().render();
    expect(effectiveStyle(node)).toContain('height: 1px');
    expect(effectiveStyle(node)).toContain('background-color: light-dark(#e2e5ea, #2a323d)');
  });

  it('ProgressBar splits the track by flex weights (640/360 at 64%)', () => {
    // One level in: spec B14's role=progressbar host wraps the track (C# twin does the same).
    const node = new ProgressBar(0.64).render().children[0];
    expect(effectiveStyle(node.children[0])).toContain('flex: 640 1 0%');
    expect(effectiveStyle(node.children[1])).toContain('flex: 360 1 0%');
  });

  it('ProgressBar announces the value it PAINTS, between thousandths', () => {
    // The host is what carries role=progressbar, so this reads it rather than the track.
    //
    // The C# side pins this in `TheAnnouncedValueIsTheOneTheBarIsDrawnFrom`, and until this test
    // existed the runtime twin could announce the caller's raw number instead of the quantized one
    // and the whole vitest suite stayed green — 131 files, 1080 tests, measured. The C# suite would
    // still have required 0.45, so the two sides would have disagreed with nothing to say so. The
    // exact values matter: 0.4504 and 0.4996 are BETWEEN the thousandths the flex weights land on,
    // which is the only place the raw and the painted value differ.
    for (const [given, announced, weights] of [
      [0.4504, '0.45', ['flex: 450 1 0%', 'flex: 550 1 0%']],
      [0.4996, '0.5', ['flex: 500 1 0%', 'flex: 500 1 0%']],
    ] as const) {
      const host = new ProgressBar(given).render();

      expect(host.attributes['role']).toBe('progressbar');
      expect(host.attributes['aria-valuenow']).toBe(announced);
      expect(effectiveStyle(host.children[0].children[0])).toContain(weights[0]);
      expect(effectiveStyle(host.children[0].children[1])).toContain(weights[1]);
    }
  });

  it('Filter chip toggles through a lowered button and fires onPressed', () => {
    let toggled = false;
    const node = new Chip(VisualNode.fromString('Income'), 'filter', false, () => {
      toggled = true;
    }).render();
    expect(node.tag).toBe('button');
    (node.events.click as () => void)();
    expect(toggled).toBe(true);
  });
});
