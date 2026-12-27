/**
 * When an ask is answered (#676): after the write of the render the same handler asked for, whichever of the two came first,
 * and at once with none on its way. Driven through a page, as an app is.
 */
import { afterEach, beforeAll, beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { GlobalKey } from '../shared/components/GlobalKey';
import { photonTheme } from '../shared/design-system.generated';
import { KEY_MARKER } from '../shared/key-marks';
import { setPhotonTheme } from '../shared/photon-context';
import { Column, Text } from '../shared/vocabulary';

setPhotonTheme(photonTheme);

const settled = async () => {
  for (let turn = 0; turn < 5; turn++) await new Promise((resolve) => setTimeout(resolve, 0));
};

const key = new GlobalKey('step');

class Steps extends StatefulComponent {
  more = false;
  build() {
    const column = new Column();
    column.add(new Text('the first step', 'bodyM', photonTheme.textPrimary));
    if (this.more) {
      const step = new Text('the next step', 'bodyM', photonTheme.textPrimary);
      step.globalKey = key;
      column.add(step);
    }
    return column;
  }
}

/** What stood under the key each time something scrolled to it. */
let shown: (string | null)[] = [];
let steps: Steps;

// The module the first ask downloads, which takes this runner longer than the turns a case waits.
beforeAll(() => import('./reveal'));

beforeEach(async () => {
  shown = [];
  document.body.innerHTML = '<div id="app"></div>';
  Object.defineProperty(document, 'scrollingElement', {
    configurable: true,
    value: document.documentElement,
  });
  Object.defineProperty(document.documentElement, 'scrollHeight', {
    configurable: true,
    value: 5000,
  });
  Element.prototype.getClientRects = () => [new DOMRect(0, 900, 100, 50)] as unknown as DOMRectList;
  Element.prototype.getBoundingClientRect = () => new DOMRect(0, 900, 100, 50);
  Element.prototype.scrollTo = function () {
    shown.push(document.querySelector(`[${KEY_MARKER}]`)?.textContent ?? null);
  } as typeof Element.prototype.scrollTo;
  steps = new Steps();
  steps.mount(document.getElementById('app')!);
  await settled();
});

afterEach(() => {
  steps.unmount();
  document.body.innerHTML = '';
});

/** A handler's `SetState`. */
const set = (change: () => void) =>
  (steps as unknown as { setState(change: () => void): void }).setState(change);
const add = () => set(() => (steps.more = true));

describe('an ask to bring a node into view', () => {
  it('shows the node the same handler adds, when it asks after the state is set', async () => {
    add();
    key.ensureVisible('start');
    await settled();
    expect(shown).toEqual(['the next step']);
  });

  it('and when it asks before', async () => {
    key.ensureVisible('start');
    add();
    await settled();
    expect(shown).toEqual(['the next step']);
  });

  it('is answered with no render on its way', async () => {
    add();
    await settled();
    expect(shown).toEqual([]);
    key.ensureVisible('start');
    await settled();
    expect(shown).toEqual(['the next step']);
  });

  it('is answered once', async () => {
    add();
    key.ensureVisible('start');
    key.ensureVisible('start');
    await settled();
    set(() => {});
    await settled();
    expect(shown).toHaveLength(1);
  });
});
