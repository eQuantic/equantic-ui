/**
 * The web half of the one focus walk (#1897): the driver (`focus-manager.ts`) hands the transpiled `FocusManager` the
 * document's stops and moves the focus where it answers, driven here as the browser drives it: a `keydown` of Tab with
 * its flags on the focused element, which bubbles to the window, and a press that moves the focus on its `mousedown`.
 * The scenarios are `focus-traversal`'s that name the web; Photon's twin is `FocusNodeHostTests`.
 *
 * happy-dom performs no default action for a key, so a Tab the driver lets through is the BROWSER's: the specs that
 * read it say what the browser does then, from the page's order as the browser walks it.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { FocusAttachment } from '../shared/components/FocusAttachment';
import { FocusManager } from '../shared/components/FocusManager';
import { FocusNode } from '../shared/components/FocusNode';
import { FocusScopeNode } from '../shared/components/FocusScopeNode';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import type { TraversalEdgeBehaviorValue } from '../shared/enums.generated';
import { Overlay } from '../shared/overlay-nodes';
import { Box, BoxStyle, Column, Pressable, Stack, Text, TextEntry } from '../shared/vocabulary';
import { Focus, FocusScope } from '../shared/focus-nodes';
import { commitFocusNodes, installFocusManager, resetFocusManager, type FocusHostAnswer } from './focus-manager';
import { declarationFor, gateCompactUntil, gateExpandedFrom, hashDeclaration } from '../shared/style-atomizer';
import { holdingPlaces } from './held-places';
import { resetFocusRing } from './focus-ring';
import { resetShortcuts } from './shortcuts';

setPhotonTheme(photonTheme);

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

async function until(seen: () => boolean, frames = 30): Promise<void> {
  for (let frame = 0; frame < frames && !seen(); frame++) await nextFrame();
  expect(seen()).toBe(true);
}

/** A control as an app writes one: a pressable whose label names it. */
function control(name: string, onPressed: () => void = () => {}): Pressable {
  return new Pressable(
    new Box(new BoxStyle({ width: 80, height: 24 }), new Text(name, 'bodyM', photonTheme.textPrimary)),
    onPressed, name);
}

/** The atomic class a ScrollView's lowering writes for a box that scrolls down. */
const SCROLLS_DOWN = `eq-${hashDeclaration(declarationFor('overflow-y', 'auto'))}`;

const named = (name: string) => document.querySelector(`[aria-label="${name}"]`) as HTMLElement;
const focusedName = () => document.activeElement?.getAttribute('aria-label') ?? null;

/** A Tab as the browser sends it: on the focused element, bubbling to the window. Answers whether it was taken. */
function tab(shift = false): KeyboardEvent {
  const event = new KeyboardEvent('keydown', { key: 'Tab', shiftKey: shift, bubbles: true, cancelable: true });
  (document.activeElement ?? document.body).dispatchEvent(event);
  return event;
}

/** A press as a browser makes it: the mousedown moves the focus unless the control cancels it, and the click follows. */
function pointerPress(target: HTMLElement): void {
  const down = new MouseEvent('mousedown', { bubbles: true, cancelable: true, button: 0 });
  target.dispatchEvent(down);
  if (!down.defaultPrevented) target.focus();
  target.dispatchEvent(new MouseEvent('mouseup', { bubbles: true, cancelable: true, button: 0 }));
  target.click();
}

function mount(page: StatefulComponent): HTMLElement {
  const host = document.createElement('div');
  document.body.appendChild(host);
  page.mount(host);
  return host;
}

/** Buttons A, B, C and D; B and C inside a scope with the given edge, each of the four with a node of its own. */
class Scoped extends StatefulComponent {
  readonly nodes: Record<string, FocusNode> = { A: new FocusNode(), B: new FocusNode(), C: new FocusNode(), D: new FocusNode() };
  readonly scope = new FocusScopeNode();

  constructor(
    private readonly edge: TraversalEdgeBehaviorValue | null,
    private readonly directionalEdge: TraversalEdgeBehaviorValue | null = null,
  ) {
    super();
  }

  build(): never {
    const page = new Column(4);
    const inner = new Column(4);
    inner.add(new Focus(control('B'), this.nodes.B) as never);
    inner.add(new Focus(control('C'), this.nodes.C) as never);
    page.add(new Focus(control('A'), this.nodes.A) as never);
    page.add(new FocusScope(inner, this.scope, false, null, this.edge, this.directionalEdge) as never);
    page.add(new Focus(control('D'), this.nodes.D) as never);
    return page as never;
  }
}

/**
 * Draws the four controls of `Scoped` as a column, since happy-dom lays nothing out, and notes each box read in `read`.
 */
function drawColumn(read: string[] = []): { mockRestore(): void } {
  const tops: Record<string, number> = { A: 0, B: 30, C: 60, D: 90 };
  return vi.spyOn(Element.prototype, 'getBoundingClientRect').mockImplementation(function (this: Element) {
    const name = this.getAttribute('aria-label') ?? this.tagName;
    read.push(name);
    const top = tops[name] ?? 0;
    return { x: 0, y: top, left: 0, top, width: 80, height: 24, right: 80, bottom: top + 24, toJSON: () => ({}) } as DOMRect;
  });
}

describe('the focus manager on the web', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
  });

  afterEach(() => {
    resetShortcuts();
    resetFocusManager();
  });

  it('moves Tab and Shift+Tab through the stops in document order', async () => {
    mount(new Scoped('parentScope'));
    await nextFrame();
    named('A').focus();

    expect(tab().defaultPrevented, 'the driver took the Tab').toBe(true);
    expect(focusedName()).toBe('B');
    tab();
    expect(focusedName()).toBe('C');
    tab(true);
    expect(focusedName()).toBe('B');
  });

  it('wraps inside a closed-loop scope, and never reaches the stop past it', async () => {
    mount(new Scoped('closedLoop'));
    await nextFrame();
    named('C').focus();

    expect(tab().defaultPrevented).toBe(true);
    expect(focusedName(), 'Tab from C wraps to B').toBe('B');
    expect(tab(true).defaultPrevented).toBe(true);
    expect(focusedName(), 'Shift+Tab from B wraps to C').toBe('C');
  });

  it('goes on in the enclosing scope past a parent-scope edge', async () => {
    mount(new Scoped('parentScope'));
    await nextFrame();
    named('C').focus();

    tab();
    expect(focusedName(), 'Tab from C goes on to D').toBe('D');
    named('B').focus();
    tab(true);
    expect(focusedName(), 'Shift+Tab from B goes back to A').toBe('A');
  });

  it('reads the boxes of the stops only for a move by direction, and only those of its scope (#1898)', async () => {
    const page = new Scoped(null);
    mount(page);
    await nextFrame();
    // The room of the ring is read of the control that has the focus and of what is around it (focus-ring.ts).
    resetFocusRing();
    const read: string[] = [];
    const measure = drawColumn(read);
    try {
      named('A').focus();
      tab();
      expect(focusedName()).toBe('B');
      expect(read, 'Tab and the focus reports read no box').toEqual([]);

      expect(page.nodes.B.focusInDirection('down'), 'C lies below B, in its scope').toBe(true);
      await until(() => focusedName() === 'C');
      expect([...new Set(read)].sort(), 'the stops of the scope, never A and D around it').toEqual(['B', 'C']);
    } finally {
      measure.mockRestore();
    }
  });

  it.each([
    [null, 'C'],
    ['stop', 'C'],
    ['closedLoop', 'B'],
    ['parentScope', 'D'],
  ] as const)('a scope\'s edge for a move by direction is what its FocusScope says: %s lands on %s (#1898)', async (edge, lands) => {
    const page = new Scoped(null, edge);
    mount(page);
    await nextFrame();
    const measure = drawColumn();
    try {
      named('C').focus();
      expect(page.nodes.C.focusInDirection('down'), 'it answers whether the keyboard goes anywhere').toBe(lands !== 'C');
      await nextFrame();
      await nextFrame();
      expect(focusedName(), 'C is the scope\'s last stop going down, and D lies under it in the page').toBe(lands);
    } finally {
      measure.mockRestore();
    }
  });

  it('measures a code surface by its own box, never by the textarea at its caret (#1898)', async () => {
    const page = new Scoped('parentScope');
    mount(page);
    await nextFrame();
    // A code surface as the lowering writes it: a textarea a pixel wide, at a caret far along the line.
    const surface = document.createElement('div');
    surface.setAttribute('data-eq-code', 'code-1');
    surface.innerHTML = '<textarea class="eq-code-input" aria-label="Editor"></textarea>';
    const under = document.createElement('button');
    under.setAttribute('aria-label', 'Under');
    document.body.append(surface, under);
    const boxes = new Map<Element, [number, number, number, number]>([
      [named('D'), [0, 0, 80, 24]],
      [surface, [0, 30, 600, 100]],
      [named('Editor'), [480, 35, 1, 18]],
      [under, [0, 150, 80, 24]],
    ]);
    const measure = vi.spyOn(Element.prototype, 'getBoundingClientRect').mockImplementation(function (this: Element) {
      const [left, top, width, height] = boxes.get(this) ?? [0, -500, 80, 24];
      return { x: left, y: top, left, top, width, height, right: left + width, bottom: top + height, toJSON: () => ({}) } as DOMRect;
    });
    try {
      named('D').focus();
      expect(page.nodes.D.focusInDirection('down')).toBe(true);
      await until(() => focusedName() !== 'D');
      expect(focusedName(), 'the editor is what lies under D').toBe('Editor');
    } finally {
      measure.mockRestore();
    }
  });

  it('keeps the focus where it is at a stop edge', async () => {
    mount(new Scoped('stop'));
    await nextFrame();
    named('C').focus();

    expect(tab().defaultPrevented, 'the browser must not walk on past the scope').toBe(true);
    expect(focusedName()).toBe('C');
  });

  it('lets the browser take the focus out of the page past the last stop', async () => {
    mount(new Scoped(null));
    await nextFrame();
    named('D').focus();

    const leaving = tab();
    expect(leaving.defaultPrevented, 'the browser’s own Tab leaves the page').toBe(false);
    expect(focusedName(), 'the driver moved nothing').toBe('D');
    named('A').focus();
    expect(tab(true).defaultPrevented, 'and before the first, going back').toBe(false);
  });

  it('holds what skips traversal out of the browser’s walk while its Tab leaves the page', async () => {
    class Trailing extends StatefulComponent {
      build(): never {
        const page = new Column(4);
        page.add(control('A') as never);
        page.add(new Focus(control('Skipped'), null, false, null, null, true) as never);
        return page as never;
      }
    }
    mount(new Trailing());
    await nextFrame();
    named('A').focus();

    expect(tab().defaultPrevented).toBe(false);
    expect(named('Skipped').getAttribute('tabindex'), 'the browser’s Tab cannot land on it').toBe('-1');
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(named('Skipped').hasAttribute('tabindex'), 'and it is given back once the key is done').toBe(false);
  });

  it('lets the browser enter from its own starting point when nothing holds the focus, with what the walk skips held out', async () => {
    class Entry extends StatefulComponent {
      build(): never {
        const page = new Column(4);
        page.add(new Focus(control('Skipped'), null, false, null, null, true) as never);
        page.add(control('A') as never);
        page.add(new Focus(control('Refused'), null, false, null, false) as never);
        page.add(control('B') as never);
        return page as never;
      }
    }
    mount(new Entry());
    await nextFrame();
    (document.activeElement as HTMLElement | null)?.blur?.();

    // happy-dom performs no Tab of its own, so where the browser lands is the e2e's to show (focus.spec.ts); what shows
    // here is that the key is the browser's and that it cannot land on a stop the walk would skip.
    expect(tab().defaultPrevented, 'the first Tab is the browser’s').toBe(false);
    expect(named('Skipped').getAttribute('tabindex'), 'a stop that skips traversal is held out').toBe('-1');
    expect(named('Refused').getAttribute('tabindex'), 'and one that may not take the focus').toBe('-1');
    expect(named('A').hasAttribute('tabindex'), 'a stop the walk lands on is not').toBe(false);
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(named('Skipped').hasAttribute('tabindex'), 'and the hold ends with the key').toBe(false);

    expect(tab(true).defaultPrevented, 'going back too').toBe(false);
    expect(named('Skipped').getAttribute('tabindex')).toBe('-1');
  });

  it('gives a held control back only the tabindex it held, never over one written since', async () => {
    class Trailing extends StatefulComponent {
      build(): never {
        const page = new Column(4);
        page.add(control('A') as never);
        page.add(new Focus(control('Skipped'), null, false, null, null, true) as never);
        return page as never;
      }
    }
    mount(new Trailing());
    await nextFrame();
    named('A').focus();

    expect(tab().defaultPrevented).toBe(false);
    expect(named('Skipped').getAttribute('tabindex')).toBe('-1');
    // A write lands before the key is done, and says the control is a stop of its own.
    named('Skipped').setAttribute('tabindex', '0');
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(named('Skipped').getAttribute('tabindex'), 'the write stands').toBe('0');
  });

  it('leaves a Tab the focused control consumed alone', async () => {
    mount(new Scoped(null));
    await nextFrame();
    const a = named('A');
    // A code editor indents on Tab: it prevents the key on the way, before the window hears it (#598).
    a.addEventListener('keydown', (event) => event.preventDefault());
    a.focus();

    tab();
    expect(focusedName(), 'the control keeps the keyboard').toBe('A');
  });

  it('moves NextFocus where Tab goes, after the write', async () => {
    const page = new Scoped('parentScope');
    mount(page);
    await nextFrame();
    named('A').focus();

    expect(page.nodes.A.nextFocus(), 'a stop lies ahead').toBe(true);
    expect(focusedName(), 'a request waits for the write').toBe('A');
    await until(() => focusedName() === 'B');

    // The same stop Tab reaches from A.
    named('A').focus();
    tab();
    expect(focusedName()).toBe('B');
    page.nodes.C.requestFocus();
    await until(() => focusedName() === 'C');
    expect(page.nodes.C.previousFocus()).toBe(true);
    await until(() => focusedName() === 'B');
  });

  it('applies a request after the write that removes the control holding the focus', async () => {
    const tree = new FocusNode();
    const heard: string[] = [];
    class Renaming extends StatefulComponent {
      renaming = true;

      build(): never {
        const page = new Column(4);
        if (this.renaming) {
          page.add(
            new Focus(
              control('Rename', () => {
                this.setState(() => (this.renaming = false));
                tree.requestFocus();
              }),
              null,
              false,
              (hasFocus: boolean) => heard.push(`field ${hasFocus}`),
            ) as never,
          );
        }
        page.add(
          new Focus(
            new Box(new BoxStyle({ width: 80, height: 24 }), new Text('Rows', 'bodyM', photonTheme.textPrimary)),
            tree,
            false,
            (hasFocus: boolean) => heard.push(`tree ${hasFocus}, field ${named('Rename') ? 'still there' : 'gone'}`),
          ) as never,
        );
        return page as never;
      }
    }
    mount(new Renaming());
    await nextFrame();
    pointerPress(named('Rename'));
    expect(heard).toEqual(['field true']);

    await until(() => tree.hasFocus);
    expect(document.activeElement?.getAttribute('data-eq-focus'), 'the tree’s own stop has the keyboard').toBe('node');
    expect(heard, 'the field lost the keyboard before the tree took it, and was gone by then').toEqual([
      'field true',
      'field false',
      'tree true, field gone',
    ]);
  });

  it('applies a request made inside the mutation after the write that mutation asks for', async () => {
    // The request comes before the render `setState` asks for, as a component that closes a field and asks for the
    // keyboard back in one state change writes it (TreeView's rename field, #1897).
    const tree = new FocusNode();
    const heard: string[] = [];
    class Renaming extends StatefulComponent {
      renaming = true;

      build(): never {
        const page = new Column(4);
        if (this.renaming) {
          page.add(
            new Focus(
              control('Rename', () =>
                this.setState(() => {
                  this.renaming = false;
                  tree.requestFocus();
                }),
              ),
              null,
              false,
              (hasFocus: boolean) => heard.push(`field ${hasFocus}`),
            ) as never,
          );
        }
        page.add(
          new Focus(
            new Box(new BoxStyle({ width: 80, height: 24 }), new Text('Rows', 'bodyM', photonTheme.textPrimary)),
            tree,
            false,
            (hasFocus: boolean) => heard.push(`tree ${hasFocus}, field ${named('Rename') ? 'still there' : 'gone'}`),
          ) as never,
        );
        return page as never;
      }
    }
    mount(new Renaming());
    await nextFrame();
    pointerPress(named('Rename'));
    expect(heard).toEqual(['field true']);

    await until(() => tree.hasFocus);
    expect(heard, 'the field lost the keyboard before the tree took it, and was gone by then').toEqual([
      'field true',
      'field false',
      'tree true, field gone',
    ]);
  });

  it('honours a request made before the node is first shown', async () => {
    const node = new FocusNode();
    node.requestFocus();
    class Later extends StatefulComponent {
      build(): never {
        const page = new Column(4);
        page.add(control('A') as never);
        page.add(new Focus(control('B'), node) as never);
        return page as never;
      }
    }
    mount(new Later());
    await until(() => focusedName() === 'B');
    expect(node.hasPrimaryFocus).toBe(true);
  });

  it('tells a press, and the focused control leaving', async () => {
    const node = new FocusNode();
    const heard: boolean[] = [];
    let changed = 0;
    node.changed = () => changed++;
    class Pressed extends StatefulComponent {
      shown = true;

      hide(): void {
        this.setState(() => (this.shown = false));
      }

      build(): never {
        const page = new Column(4);
        page.add(control('Other') as never);
        if (this.shown) page.add(new Focus(control('Pressed'), node, false, (hasFocus: boolean) => heard.push(hasFocus)) as never);
        return page as never;
      }
    }
    const page = new Pressed();
    mount(page);
    await nextFrame();

    pointerPress(named('Pressed'));
    expect(heard, 'onFocusChange(true) once for the press').toEqual([true]);
    expect(node.hasFocus).toBe(true);
    const before = changed;

    page.hide();
    await until(() => !node.hasFocus);
    expect(heard).toEqual([true, false]);
    expect(changed, 'the node raised Changed when its control left').toBeGreaterThan(before);
  });

  it('walks a dialog’s closed loop from code, and moves nothing for a node behind it', async () => {
    const behind = new FocusNode();
    const first = new FocusNode();
    const last = new FocusNode();
    class Dialog extends StatefulComponent {
      build(): never {
        const page = new Stack();
        page.add(new Focus(control('Behind'), behind) as never);
        const actions = new Column(4);
        actions.add(new Focus(control('Cancel'), first) as never);
        actions.add(new Focus(control('Delete'), last) as never);
        page.add(new Overlay(actions, true, 'Delete the row?') as never);
        return page as never;
      }
    }
    mount(new Dialog());
    await nextFrame();
    named('Delete').focus();

    expect(last.nextFocus(), 'the loop goes on to the dialog’s first control').toBe(true);
    await until(() => focusedName() === 'Cancel');
    expect(first.hasPrimaryFocus).toBe(true);

    // The trap's focusin guard (kept until slice 3, #1899) would pull a focus that escaped back into the dialog, so
    // where the focus ends proves nothing on its own: the control behind must never have been focused at all.
    const reachedBehind: boolean[] = [];
    named('Behind').addEventListener('focus', () => reachedBehind.push(true));
    behind.requestFocus();
    await nextFrame();
    await nextFrame();
    expect(reachedBehind, 'the manager never moves the focus behind the dialog').toEqual([]);
    expect(focusedName(), 'the control in the dialog keeps the keyboard').toBe('Cancel');
  });

  it('makes a Focus around no control a stop of its own', async () => {
    class Panel extends StatefulComponent {
      build(): never {
        const page = new Column(4);
        page.add(control('A') as never);
        page.add(new Focus(new Box(new BoxStyle({ width: 80, height: 24 }), new Text('Notes', 'bodyM', photonTheme.textPrimary))) as never);
        page.add(new Focus(control('B')) as never);
        return page as never;
      }
    }
    mount(new Panel());
    await nextFrame();
    const hosts = document.querySelectorAll('[data-eq-focus="node"]');
    expect(hosts[0].getAttribute('tabindex'), 'the panel’s host is a stop').toBe('0');
    expect(hosts[1].hasAttribute('tabindex'), 'a host around a control is none').toBe(false);

    named('A').focus();
    tab();
    expect(document.activeElement).toBe(hosts[0]);
    tab();
    expect(focusedName()).toBe('B');
  });

  it('lands a request where the stop is, and brings the stop a walk reaches into view', async () => {
    // Flutter's requestFocus scrolls nothing, and its traversal brings the stop into view (#1897): a tree given the
    // keyboard back after a rename stays where the person was, as the composite's own focus did with preventScroll.
    const page = new Scoped('parentScope');
    mount(page);
    await nextFrame();
    named('A').focus();
    const asked: (FocusOptions | undefined)[] = [];
    const focus = HTMLElement.prototype.focus;
    const spy = vi.spyOn(HTMLElement.prototype, 'focus').mockImplementation(function (this: HTMLElement, options?: FocusOptions) {
      asked.push(options);
      focus.call(this, options);
    });
    try {
      page.nodes.C.requestFocus();
      await until(() => focusedName() === 'C');
      expect(asked, 'a request scrolls nothing').toEqual([{ preventScroll: true }]);
      asked.length = 0;
      tab(true);
      expect(focusedName()).toBe('B');
      expect(asked, 'Tab brings the stop into view, as the browser’s own does').toEqual([undefined]);
      asked.length = 0;
      expect(page.nodes.B.nextFocus()).toBe(true);
      await until(() => focusedName() === 'C');
      expect(asked, 'NextFocus walks, as Tab does').toEqual([undefined]);
    } finally {
      spy.mockRestore();
    }
  });

  it('brings a requested stop into view when it shows a caret, as the textarea a code surface or a sheet types through', async () => {
    // A request scrolls nothing, but a stop that shows a caret brings it into view whatever gave it the keyboard (#1897):
    // a code surface and a sheet take the keyboard through a textarea, as a field of several lines does, and Photon brings
    // each of them into view the same way (FocusNodeHostTests).
    const node = new FocusNode();
    class Notes extends StatefulComponent {
      build(): never {
        const page = new Column(4);
        page.add(control('A') as never);
        const notes = new TextEntry('notes', null, 'Notes', null, false, false, null, false, null, 'text', null, 'bodyL', false, 3);
        page.add(new Focus(notes, node) as never);
        return page as never;
      }
    }
    mount(new Notes());
    await nextFrame();
    named('A').focus();
    const asked: (FocusOptions | undefined)[] = [];
    const focus = HTMLElement.prototype.focus;
    const spy = vi.spyOn(HTMLElement.prototype, 'focus').mockImplementation(function (this: HTMLElement, options?: FocusOptions) {
      asked.push(options);
      focus.call(this, options);
    });
    try {
      node.requestFocus();
      await until(() => document.activeElement instanceof HTMLTextAreaElement);
      expect(asked, 'the textarea is brought into view, as the browser brings a caret it focuses').toEqual([undefined]);
    } finally {
      spy.mockRestore();
    }
  });

  it('makes no stop of a Focus around a control nobody can use now', async () => {
    class Saving extends StatefulComponent {
      build(): never {
        const page = new Column(4);
        page.add(control('A') as never);
        page.add(new Focus(new TextEntry('', () => {}, 'Name', null, true)) as never);
        page.add(new Focus(new Pressable(new Text('Save', 'bodyM'), null, 'Save', null, true) as never) as never);
        page.add(control('B') as never);
        return page as never;
      }
    }
    mount(new Saving());
    await nextFrame();
    const hosts = [...document.querySelectorAll('[data-eq-focus="node"]')];
    expect(hosts.map((host) => host.hasAttribute('tabindex')), 'Tab goes past them, and a press focuses neither').toEqual([false, false]);
    named('A').focus();
    tab();
    expect(focusedName()).toBe('B');
  });

  it('makes no stop of a Focus around no control that may not take the focus', async () => {
    class Refused extends StatefulComponent {
      build(): never {
        const page = new Column(4);
        page.add(control('A') as never);
        page.add(
          new Focus(new Box(new BoxStyle({ width: 80, height: 24 }), new Text('Preview', 'bodyM', photonTheme.textPrimary)), null, false, null, false) as never,
        );
        return page as never;
      }
    }
    mount(new Refused());
    await nextFrame();
    const host = document.querySelector('[data-eq-focus="node"]') as HTMLElement;
    expect(host.hasAttribute('tabindex'), 'a press would focus a host that carried one').toBe(false);
  });
});

/** A field as an app writes one, named by its label. */
function field(name: string, value: string, selectOnFocus = false, lines = 1): TextEntry {
  return new TextEntry(value, null, name, null, false, false, null, false, null, 'text', null, 'bodyL', selectOnFocus, lines);
}

const typedIn = (name: string) => named(name) as HTMLInputElement;
const selected = (name: string) => [typedIn(name).selectionStart, typedIn(name).selectionEnd];

/** A button and two fields, each with a node of its own, and what their nodes were told. */
class Fields extends StatefulComponent {
  readonly first = new FocusNode();
  readonly second = new FocusNode();
  readonly told: string[] = [];

  constructor(
    private readonly selects = false,
    private readonly lines = 1,
  ) {
    super();
  }

  build(): never {
    const hears = (name: string) => (has: boolean) => this.told.push(`${name} ${has ? 'has it' : 'lost it'}`);
    const page = new Column(4);
    page.add(control('A') as never);
    page.add(new Focus(field('First', 'Ada', this.selects, this.lines), this.first, false, hears('First')) as never);
    page.add(new Focus(field('Second', 'Lovelace'), this.second, false, hears('Second')) as never);
    return page as never;
  }
}

describe('a field’s focus (#1900)', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    resetShortcuts();
    resetFocusManager();
  });

  it('tells the node of a field that a press, a Tab and a blur moved the focus', async () => {
    const page = new Fields();
    mount(page);
    await nextFrame();

    pointerPress(named('First'));
    expect([page.first.hasPrimaryFocus, page.second.hasFocus]).toEqual([true, false]);
    tab();
    expect(focusedName()).toBe('Second');
    typedIn('Second').blur();
    await Promise.resolve();
    expect(page.told).toEqual(['First has it', 'First lost it', 'Second has it', 'Second lost it']);
  });

  it('selects a field’s text as a Tab reaches it, on every visit, as the browser’s own Tab does', async () => {
    mount(new Fields());
    await nextFrame();
    named('A').focus();

    tab();
    expect(selected('First')).toEqual([0, 3]);
    typedIn('First').setSelectionRange(1, 1);
    tab();
    expect(selected('Second')).toEqual([0, 8]);
    tab(true);
    expect(selected('First'), 'a second visit selects again').toEqual([0, 3]);
  });

  it('leaves the caret of a field of several lines where it is as a Tab reaches it', async () => {
    mount(new Fields(false, 3));
    await nextFrame();
    named('A').focus();
    typedIn('First').setSelectionRange(1, 1);

    tab();
    expect(focusedName()).toBe('First');
    expect(selected('First')).toEqual([1, 1]);
  });

  it('puts the caret at the end of a field a request gives the keyboard to first, and leaves it where the person put it after', async () => {
    const page = new Fields();
    mount(page);
    await nextFrame();
    typedIn('First').setSelectionRange(0, 0);
    typedIn('Second').setSelectionRange(0, 0);

    page.first.requestFocus();
    await until(() => focusedName() === 'First');
    expect(selected('First')).toEqual([3, 3]);

    typedIn('First').setSelectionRange(0, 0);
    page.second.requestFocus();
    await until(() => focusedName() === 'Second');
    page.first.requestFocus();
    await until(() => focusedName() === 'First');
    expect(selected('First'), 'the person has been in it: the caret before the text is theirs').toEqual([0, 0]);
  });

  it('leaves the caret where the person had it as a dialog closes and gives the field the keyboard back', async () => {
    class Asking extends StatefulComponent {
      asking = false;
      ask(asking: boolean): void {
        this.setState(() => (this.asking = asking));
      }
      build(): never {
        const page = new Stack();
        page.add(new Focus(field('Typed', 'Ada')) as never);
        if (this.asking) page.add(new Overlay(control('Cancel'), true, 'Sure?') as never);
        return page as never;
      }
    }
    const page = new Asking();
    mount(page);
    await nextFrame();
    typedIn('Typed').focus();
    typedIn('Typed').setSelectionRange(1, 1);

    page.ask(true);
    await until(() => focusedName() === 'Cancel');
    page.ask(false);
    await until(() => focusedName() === 'Typed');
    expect(selected('Typed'), 'no Tab brought it here, so nothing is selected').toEqual([1, 1]);
  });

  it('leaves the caret of the textarea a surface types through to its model', async () => {
    document.body.innerHTML =
      '<input aria-label="A" /><div data-eq-focus="node"><textarea class="eq-code-input" aria-label="Code">var x</textarea></div>';
    const node = new FocusNode();
    named('Code').parentElement!.addEventListener('eq-focus', (event) => {
      (event as CustomEvent<FocusHostAnswer>).detail.attachment = new FocusAttachment(node, null, false);
    });
    typedIn('Code').setSelectionRange(0, 0);
    installFocusManager();
    commitFocusNodes();

    node.requestFocus();
    await until(() => focusedName() === 'Code');
    expect(selected('Code'), 'the end of the text would move the caret of the code').toEqual([0, 0]);
  });

  it('selects the text of a field that selects on focus, whatever gave it the keyboard', async () => {
    const page = new Fields(true);
    mount(page);
    await nextFrame();
    typedIn('First').setSelectionRange(0, 0);

    page.first.requestFocus();
    await until(() => focusedName() === 'First');
    expect(selected('First')).toEqual([0, 3]);
  });

  it('gives an autofocus the keyboard a button had, and leaves it with a field', async () => {
    class Growing extends StatefulComponent {
      grown = false;
      build(): never {
        const page = new Column(4);
        page.add(control('A') as never);
        page.add(field('Typed', 'x') as never);
        if (this.grown) page.add(new Focus(field('New', ''), null, true) as never);
        return page as never;
      }
      grow(shown: boolean): void {
        this.setState(() => (this.grown = shown));
      }
    }
    const page = new Growing();
    mount(page);
    await nextFrame();

    named('Typed').focus();
    page.grow(true);
    await nextFrame();
    await nextFrame();
    expect(focusedName(), 'somebody is typing').toBe('Typed');

    page.grow(false);
    await nextFrame();
    named('A').focus();
    page.grow(true);
    await until(() => focusedName() === 'New');
  });

  it('leaves the keyboard with a field somebody typed in before anything listened', async () => {
    // A page with no node installs no driver, and the first `Focus` it shows brings it.
    const typed = document.body.appendChild(document.createElement('input'));
    typed.setAttribute('aria-label', 'Typed');
    typed.focus();
    class Late extends StatefulComponent {
      build(): never {
        return new Focus(field('New', ''), null, true) as never;
      }
    }

    mount(new Late());
    await nextFrame();
    await nextFrame();
    expect(focusedName()).toBe('Typed');
  });

  it('leaves the keyboard with a frame an autofocus would take it from, since somebody may be typing in it', async () => {
    class Framed extends StatefulComponent {
      readonly node = new FocusNode();
      grown = false;
      build(): never {
        const page = new Column(4);
        page.add(new Focus(control('A'), this.node) as never);
        if (this.grown) page.add(new Focus(field('New', ''), null, true) as never);
        return page as never;
      }
      grow(): void {
        this.setState(() => (this.grown = true));
      }
    }
    const page = new Framed();
    mount(page);
    const frame = document.body.appendChild(document.createElement('iframe'));
    frame.tabIndex = 0;
    await nextFrame();
    frame.focus();
    expect(document.activeElement).toBe(frame);

    page.grow();
    await nextFrame();
    await nextFrame();
    expect(document.activeElement, 'the page cannot read who types in the frame').toBe(frame);
  });

  it('takes the focus from every node while another window has the keyboard, and gives it back with the window', async () => {
    const page = new Fields();
    mount(page);
    await nextFrame();
    named('First').focus();
    const windowHasFocus = vi.spyOn(document, 'hasFocus').mockReturnValue(false);

    window.dispatchEvent(new FocusEvent('blur'));
    await new Promise((resolve) => setTimeout(resolve, 1));
    expect(page.first.hasFocus).toBe(false);
    expect(focusedName(), 'the page keeps its focused element').toBe('First');

    windowHasFocus.mockReturnValue(true);
    window.dispatchEvent(new FocusEvent('focus'));
    expect(page.first.hasPrimaryFocus).toBe(true);
    expect(page.told).toEqual(['First has it', 'First lost it', 'First has it']);
  });

  it('gives no node the focus on a page opened where the keyboard is not, until its window has it', async () => {
    const windowHasFocus = vi.spyOn(document, 'hasFocus').mockReturnValue(false);
    const page = new Fields();
    mount(page);
    page.first.requestFocus();
    await until(() => focusedName() === 'First');
    expect(page.first.hasFocus, 'what is typed goes to another window').toBe(false);
    expect(page.told).toEqual([]);

    windowHasFocus.mockReturnValue(true);
    window.dispatchEvent(new FocusEvent('focus'));
    expect(page.first.hasPrimaryFocus).toBe(true);
    expect(page.told).toEqual(['First has it']);
  });

  it('keeps the nodes as they are when the window’s blur is a frame of the page taking the keyboard', async () => {
    const page = new Fields();
    mount(page);
    const frame = document.body.appendChild(document.createElement('iframe'));
    frame.tabIndex = 0;
    await nextFrame();
    named('First').focus();
    vi.spyOn(document, 'hasFocus').mockReturnValue(true);

    frame.focus();
    window.dispatchEvent(new FocusEvent('blur'));
    await new Promise((resolve) => setTimeout(resolve, 1));
    page.second.requestFocus();
    await until(() => focusedName() === 'Second');
    expect(page.second.hasPrimaryFocus, 'a suspended manager would have told it nothing').toBe(true);
  });

  it('arrives at the field the server’s page focused, whose caret nobody has placed', async () => {
    // The browser focuses an `autofocus` as it parses the page, before the runtime listens.
    document.body.innerHTML =
      '<div data-eq-focus="node"><input aria-label="Typed" autofocus value="Ada" /></div><input aria-label="Other" value="x" />';
    const input = typedIn('Typed');
    input.focus();
    input.setSelectionRange(0, 0);
    const heard: string[] = [];
    input.addEventListener('focus', () => heard.push('focus'));
    installFocusManager();

    commitFocusNodes();
    expect(selected('Typed')).toEqual([3, 3]);
    expect(heard, 'its handlers, attached since, hear it').toEqual(['focus']);

    input.setSelectionRange(0, 0);
    commitFocusNodes();
    expect(selected('Typed'), 'arrived at once: the caret is the person’s after').toEqual([0, 0]);
  });

  it('leaves the caret of a field the person pressed before anything listened where they put it', async () => {
    document.body.innerHTML = '<div data-eq-focus="node"><input aria-label="Typed" value="Ada" /></div>';
    typedIn('Typed').focus();
    typedIn('Typed').setSelectionRange(0, 0);
    installFocusManager();

    commitFocusNodes();
    expect(selected('Typed'), 'no autofocus put it there, so a person did').toEqual([0, 0]);
  });
});

describe('a page with no focus node', () => {
  beforeEach(() => {
    resetFocusManager();
    installFocusManager();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    resetFocusManager();
    document.body.innerHTML = '';
  });

  it('reads nothing when the focus moves, as a sheet’s roving cells move it on every arrow', async () => {
    document.body.innerHTML = '<button aria-label="A">A</button><div tabindex="-1" aria-label="Cell">1</div>';
    named('A').focus();
    const reads = vi.spyOn(document, 'querySelectorAll');

    named('Cell').focus();
    named('A').blur();
    named('A').focus();
    (document.activeElement as HTMLElement).blur();
    await Promise.resolve();

    expect(reads, 'no snapshot is built for a focus no node hears').not.toHaveBeenCalled();
  });

  it('still reports a focus change once a Focus host is in the page', async () => {
    document.body.innerHTML = '<button aria-label="A">A</button><div data-eq-focus="node"><button aria-label="B">B</button></div>';
    const reads = vi.spyOn(document, 'querySelectorAll');

    named('B').focus();

    expect(reads, 'the snapshot is read for the host').toHaveBeenCalled();
  });
});

describe('the document the manager is told of (#1900)', () => {
  /** A page's stops, B under a mark of its own, so the driver keeps up with the page. */
  const PAGE = `
    <button aria-label="A">A</button>
    <div id="around"><div id="host" data-eq-focus="node"><button aria-label="B">B</button></div></div>
    <button aria-label="C">C</button>`;
  /** The query that reads every stop there may be: the one a page of many fields pays for. */
  const readings = (query: { mock: { calls: unknown[][] } }) =>
    query.mock.calls.filter(([selector]) => String(selector).includes('a[href]')).length;

  let wide = true;

  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
    installFocusManager();
    wide = true;
    vi.stubGlobal('matchMedia', (media: string) => ({ matches: wide, media, addEventListener: () => {}, removeEventListener: () => {} }));
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
    resetShortcuts();
    resetFocusManager();
    document.body.innerHTML = '';
  });

  /** Two fields, the first with a count of what is typed in it, and a control the page may add between them. */
  class Typed extends StatefulComponent {
    value = '';
    more = false;
    write(change: () => void): void {
      this.setState(change);
    }
    build(): never {
      const all = new Column(4);
      all.add(new Focus(field('First', this.value)) as never);
      all.add(new Text(`${this.value.length} of 20`, 'bodyS', photonTheme.textPrimary) as never);
      if (this.more) all.add(control('More') as never);
      all.add(new Focus(field('Second', 'still')) as never);
      return all as never;
    }
  }

  it('reads the stops once for all the keys typed in a field, and again when a write adds one', async () => {
    const page = new Typed();
    mount(page);
    await nextFrame();
    typedIn('First').focus();
    const query = vi.spyOn(document, 'querySelectorAll');
    const told = vi.spyOn(FocusManager.prototype, 'attach');

    for (const value of ['a', 'ac', 'acm', 'acme']) {
      page.write(() => (page.value = value));
      await nextFrame();
    }
    expect(typedIn('First').value).toBe('acme');
    expect(document.body.textContent).toContain('4 of 20');
    expect(told.mock.calls.length, 'the manager is told after every write').toBeGreaterThanOrEqual(4);
    expect(readings(query), 'no key moved a stop').toBe(0);
    // The text of an element replaced whole, as the region that says a carry aloud is written: a node goes and one comes.
    document.body.appendChild(document.createElement('p'));
    commitFocusNodes();
    query.mockClear();
    document.querySelector('p')!.textContent = 'moved to 2 of 3';
    commitFocusNodes();
    expect(readings(query), 'nor did a text replaced whole').toBe(0);
    // A page scrolled away from its start is held there while a box in it is measured, at every write (#3420).
    document.documentElement.scrollTop = 40;
    let held = 0;
    holdingPlaces([document.querySelector('p')], () => (held = document.querySelectorAll('[data-eq-hold]').length));
    document.documentElement.scrollTop = 0;
    query.mockClear();
    commitFocusNodes();
    expect(held).toBe(1);
    expect(readings(query), 'nor what held the page where it stands').toBe(0);

    page.write(() => (page.more = true));
    await nextFrame();
    expect(readings(query), 'a stop came').toBe(1);
    tab();
    expect(focusedName()).toBe('More');
  });

  const around = () => document.getElementById('around')!;
  const changes: [string, () => void, string][] = [
    ['a tabindex that takes it out of the walk', () => named('B').setAttribute('tabindex', '-1'), 'C'],
    ['disabled', () => ((named('B') as HTMLButtonElement).disabled = true), 'C'],
    ['hidden, around it', () => (around().hidden = true), 'C'],
    ['inert, around it', () => around().setAttribute('inert', ''), 'C'],
    ['an exit, around it', () => around().setAttribute('data-eq-exiting', ''), 'C'],
    ['an arm the window hides, around it', () => (around().className = `eq-a ${gateCompactUntil(600)}`), 'C'],
    ['its removal', () => named('B').remove(), 'C'],
    ['its move past C', () => document.body.append(around()), 'C'],
    ['a control before it', () => around().insertAdjacentHTML('beforebegin', '<a href="#x" aria-label="New">x</a>'), 'New'],
    ['a layer that opens around it', () => around().setAttribute('data-eq-trap', ''), 'B'],
  ];

  it.each(changes)('sees what a write of any hand does to a stop at the next Tab: %s', async (_, change, next) => {
    for (const settled of [false, true]) {
      document.body.innerHTML = PAGE;
      resetFocusManager();
      installFocusManager();
      named('A').focus();
      commitFocusNodes();
      tab();
      expect(focusedName(), 'before the change').toBe('B');
      named('A').focus();

      change();
      if (settled) await Promise.resolve();
      tab();
      expect(focusedName(), settled ? 'once the browser told of it' : 'in the same turn').toBe(next);
    }
  });

  it('sees an arm the window hides as it narrows, with nothing written', () => {
    document.body.innerHTML = PAGE;
    around().className = gateExpandedFrom(840);
    named('A').focus();
    commitFocusNodes();
    tab();
    expect(focusedName()).toBe('B');
    named('A').focus();

    wide = false;
    tab();
    expect(focusedName()).toBe('C');
  });

  it('asks a host for its node again when nothing was written, since a build may give it another', () => {
    document.body.innerHTML = PAGE;
    let node = new FocusNode();
    document.getElementById('host')!.addEventListener('eq-focus', (event) => {
      (event as CustomEvent<FocusHostAnswer>).detail.attachment = new FocusAttachment(node, null, false);
    });
    named('B').focus();
    commitFocusNodes();
    const first = node;
    expect(first.hasPrimaryFocus).toBe(true);

    node = new FocusNode();
    commitFocusNodes();
    expect([first.hasPrimaryFocus, node.hasPrimaryFocus]).toEqual([false, true]);
  });

  it('watches every attribute it reads a stop from', () => {
    const asked = new Set<string>();
    const selectors = (selector: string) => [...selector.matchAll(/\[([\w-]+)/g)].forEach(([, name]) => asked.add(name));
    const { getAttribute, closest } = Element.prototype;
    vi.spyOn(Element.prototype, 'getAttribute').mockImplementation(function (this: Element, name: string) {
      asked.add(name.toLowerCase());
      return getAttribute.call(this, name);
    });
    vi.spyOn(Element.prototype, 'closest').mockImplementation(function (this: Element, selector: string) {
      selectors(selector);
      return closest.call(this, selector);
    });
    const query = vi.spyOn(document, 'querySelectorAll');
    const observe = vi.spyOn(MutationObserver.prototype, 'observe');
    document.body.innerHTML = `${PAGE}
      <a href="#a">a</a><input type="hidden"><p contenteditable>p</p><audio controls></audio><video controls></video>
      <iframe></iframe><details><summary>s</summary></details><fieldset disabled><select></select></fieldset>`;
    asked.clear();

    commitFocusNodes();

    for (const [selector] of query.mock.calls) selectors(selector);
    const watched = observe.mock.calls.flatMap(([, options]) => options?.attributeFilter ?? []);
    expect(asked.size, 'the reading was heard').toBeGreaterThan(8);
    expect([...asked].filter((name) => !watched.includes(name))).toEqual([]);
  });
});

describe('content the manager does not own', () => {
  /** A page as an escape hatch writes it: raw markup with an input and a link, a frame, a native select. */
  function page(): Record<string, HTMLElement> {
    document.body.innerHTML = `
      <button aria-label="A">A</button>
      <div data-raw-markup><input aria-label="Field"><a href="#here" aria-label="Link">here</a></div>
      <iframe aria-label="Frame" srcdoc="<button>Inside</button>"></iframe>
      <select aria-label="Choice"><option>one</option></select>
      <button aria-label="B">B</button>`;
    return {
      A: named('A'),
      Field: named('Field'),
      Link: named('Link'),
      Frame: named('Frame'),
      Choice: named('Choice'),
      B: named('B'),
    };
  }

  /** The order the browser's own Tab walks this page in, and what it does with a Tab the driver lets through: the
   * next of these, entering the frame's document at the frame's place and leaving the page past the last. */
  const BROWSER_ORDER = ['A', 'Field', 'Link', 'Frame', 'Choice', 'B'];

  function browserTab(elements: Record<string, HTMLElement>, shift: boolean): void {
    const at = BROWSER_ORDER.indexOf(focusedName() ?? '');
    const next = BROWSER_ORDER[at + (shift ? -1 : 1)];
    if (next) elements[next].focus();
    else (document.activeElement as HTMLElement | null)?.blur();
  }

  /** Presses Tab; answers who moved the focus: the driver, or the browser. */
  function press(elements: Record<string, HTMLElement>, shift = false): 'driver' | 'browser' {
    const event = tab(shift);
    if (event.defaultPrevented) return 'driver';
    browserTab(elements, shift);
    return 'browser';
  }

  beforeEach(() => {
    resetFocusManager();
    installFocusManager();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
    resetFocusManager();
    document.body.innerHTML = '';
  });

  it('reaches the raw input and link, the frame’s document, the select and B in the browser’s order', () => {
    const elements = page();
    elements.A.focus();
    const walked: string[] = [];
    const movers: string[] = [];
    for (let i = 0; i < 5; i++) {
      movers.push(press(elements));
      walked.push(focusedName() ?? 'nothing');
    }
    expect(walked).toEqual(['Field', 'Link', 'Frame', 'Choice', 'B']);
    // The frame holds a document the outer page cannot walk: the browser's own Tab enters it from the stop beside it.
    expect(movers).toEqual(['driver', 'driver', 'browser', 'driver', 'driver']);
  });

  it('walks back the same way, and lets the browser leave the page past the last', () => {
    const elements = page();
    elements.B.focus();
    const walked: string[] = [];
    const movers: string[] = [];
    for (let i = 0; i < 5; i++) {
      movers.push(press(elements, true));
      walked.push(focusedName() ?? 'nothing');
    }
    expect(walked).toEqual(['Choice', 'Frame', 'Link', 'Field', 'A']);
    // Back into the frame's document from the stop after it is the browser's own Shift+Tab; every other step the driver's.
    expect(movers).toEqual(['driver', 'browser', 'driver', 'driver', 'driver']);
    expect(press(elements, true), 'Shift+Tab before A leaves the page').toBe('browser');
  });

  it('walks into a subtree hidden from readers, as the browser’s own Tab does', () => {
    // Measured in Chromium (#1897): a code surface draws its lines, and the buttons that unfold its unchanged runs,
    // under aria-hidden, and the browser's Tab reaches those buttons.
    document.body.innerHTML = `
      <button aria-label="A">A</button>
      <div aria-hidden="true"><button aria-label="Unfold">23 unchanged lines</button></div>
      <button aria-label="B">B</button>`;
    named('A').focus();
    expect(tab().defaultPrevented).toBe(true);
    expect(focusedName()).toBe('Unfold');
    expect(tab().defaultPrevented).toBe(true);
    expect(focusedName()).toBe('B');
    expect(tab(true).defaultPrevented).toBe(true);
    expect(focusedName(), 'and back').toBe('Unfold');
  });

  it('stops at a scroller that holds nothing focusable, as Chromium’s own Tab does, and only there', () => {
    // Measured in Chromium (#1897): a box that scrolls and holds no control is a stop of the browser's walk.
    // Rows is lowered as a ScrollView writes it, by atomic class; Notes as an escape hatch writes one, inline.
    document.body.innerHTML = `
      <button aria-label="A">A</button>
      <div aria-label="Rows" class="${SCROLLS_DOWN}">rows</div>
      <div aria-label="Notes" style="overflow-x: scroll">notes</div>
      <div aria-label="Controls" class="${SCROLLS_DOWN}"><button aria-label="Inside">Inside</button></div>
      <div aria-label="Short" class="${SCROLLS_DOWN}">short</div>
      <button aria-label="B">B</button>`;
    // happy-dom lays nothing out: the boxes say how much they hold, and how much they show.
    const sized = (name: string, content: number) => {
      Object.defineProperty(named(name), 'scrollHeight', { configurable: true, get: () => content });
      Object.defineProperty(named(name), 'clientHeight', { configurable: true, get: () => 100 });
    };
    sized('Rows', 4000);
    sized('Controls', 4000);
    sized('Short', 100);
    Object.defineProperty(named('Notes'), 'scrollWidth', { configurable: true, get: () => 900 });
    Object.defineProperty(named('Notes'), 'clientWidth', { configurable: true, get: () => 300 });
    named('A').focus();
    const walked: string[] = [];
    for (let i = 0; i < 4; i++) {
      expect(tab().defaultPrevented).toBe(true);
      walked.push(focusedName() ?? 'nothing');
    }
    // A scroller holding a control is no stop (the control is), and one with nothing to scroll is no scroller.
    expect(walked).toEqual(['Rows', 'Notes', 'Inside', 'B']);
    tab(true);
    tab(true);
    tab(true);
    expect(focusedName(), 'and back').toBe('Rows');
  });

  it('finds the scrollers from the markup: no style is read, and only a box that may scroll is measured', () => {
    const plain = Array.from({ length: 500 }, (_, i) => `<div><span>${i}</span></div>`).join('');
    document.body.innerHTML = `<button aria-label="A">A</button>${plain}
      <div aria-label="Rows" class="${SCROLLS_DOWN}">rows</div><button aria-label="B">B</button>`;
    const measured: Element[] = [];
    for (const element of Array.from(document.querySelectorAll('div'))) {
      Object.defineProperty(element, 'scrollHeight', {
        configurable: true,
        get: () => {
          measured.push(element);
          return element === named('Rows') ? 4000 : 0;
        },
      });
    }
    Object.defineProperty(named('Rows'), 'clientHeight', { configurable: true, get: () => 100 });
    resetFocusRing();
    const styles = vi.spyOn(window, 'getComputedStyle');
    named('A').focus();

    tab();

    expect(focusedName()).toBe('Rows');
    expect(styles, 'a Tab reads no element’s style').not.toHaveBeenCalled();
    expect(new Set(measured), 'of 501 boxes, the one that may scroll is the one measured').toEqual(new Set([named('Rows')]));
  });

  it('ends a Tab the modal layer cannot take, holding the keyboard, rather than asking again for ever', () => {
    document.body.innerHTML = `
      <button aria-label="Behind">Behind</button>
      <div data-eq-trap tabindex="-1" aria-label="Layer"><p>Nothing to press</p></div>`;
    named('Behind').focus();
    // A stylesheet hides the layer, so the browser will not focus it: focus() does nothing. Bounded, so a driver
    // that asks for ever fails here instead of hanging the run.
    let asked = 0;
    named('Layer').focus = () => {
      asked++;
      if (asked > 5) throw new Error('the layer was asked for the focus again and again');
    };

    const event = tab();

    expect(asked, 'the layer is asked once, and a refusal repeated ends the key').toBeLessThanOrEqual(2);
    expect(event.defaultPrevented, 'the keyboard stays held: nothing behind the layer takes it').toBe(true);
  });

  it('stops at a scroller whose only focusables the browser does not count: hidden, inert, leaving or in a closed arm', () => {
    vi.stubGlobal('matchMedia', (media: string) => ({ matches: false, media, addEventListener: () => {}, removeEventListener: () => {} }));
    const closedArm = gateExpandedFrom(840);
    document.body.innerHTML = `
      <button aria-label="A">A</button>
      <div aria-label="Hidden" class="${SCROLLS_DOWN}"><button hidden aria-label="H">H</button></div>
      <div aria-label="Inert" class="${SCROLLS_DOWN}"><div inert><button aria-label="I">I</button></div></div>
      <div aria-label="Leaving" class="${SCROLLS_DOWN}"><div data-eq-exiting><button aria-label="L">L</button></div></div>
      <div aria-label="Arm" class="${SCROLLS_DOWN}"><div class="${closedArm}"><button aria-label="C">C</button></div></div>
      <div aria-label="Roving" class="${SCROLLS_DOWN}"><div tabindex="-1" aria-label="Cell">cell</div></div>
      <button aria-label="B">B</button>`;
    for (const name of ['Hidden', 'Inert', 'Leaving', 'Arm', 'Roving']) {
      Object.defineProperty(named(name), 'scrollHeight', { configurable: true, get: () => 4000 });
      Object.defineProperty(named(name), 'clientHeight', { configurable: true, get: () => 100 });
    }
    named('A').focus();
    const walked: string[] = [];
    for (let i = 0; i < 5; i++) {
      tab();
      walked.push(focusedName() ?? 'nothing');
    }
    // A control Tab does not reach leaves the scroller a stop too, as measured in Chromium 145 (#2823).
    expect(walked).toEqual(['Hidden', 'Inert', 'Leaving', 'Arm', 'Roving']);
    tab();
    expect(focusedName()).toBe('B');
  });

  it('stops at the inner of two scrollers alone, as Chromium’s own Tab does (#2823)', () => {
    document.body.innerHTML = `
      <button aria-label="A">A</button>
      <div aria-label="Outer" class="${SCROLLS_DOWN}"><div aria-label="Inner" class="${SCROLLS_DOWN}">rows</div></div>
      <button aria-label="B">B</button>`;
    for (const name of ['Outer', 'Inner']) {
      Object.defineProperty(named(name), 'scrollHeight', { configurable: true, get: () => 4000 });
      Object.defineProperty(named(name), 'clientHeight', { configurable: true, get: () => 100 });
    }
    named('A').focus();
    tab();
    expect(focusedName()).toBe('Inner');
    tab();
    expect(focusedName()).toBe('B');
    tab(true);
    tab(true);
    expect(focusedName(), 'and back').toBe('A');
  });

  it('stops in Firefox at every box that scrolls, whatever it holds, as Firefox’s own Tab does (#2823)', () => {
    // Measured in Firefox 146: a box that scrolls on an axis and holds more than it shows on any axis is a stop before
    // what it holds, unless it says tabindex="-1" itself.
    vi.stubGlobal('mozInnerScreenX', 0);
    document.body.innerHTML = `
      <button aria-label="A">A</button>
      <div aria-label="Outer" class="${SCROLLS_DOWN}"><div aria-label="Inner" class="${SCROLLS_DOWN}"><button aria-label="Inside">Inside</button></div></div>
      <div aria-label="Own" class="${SCROLLS_DOWN}" tabindex="-1"><button aria-label="Held">Held</button></div>
      <div aria-label="Across" style="overflow-x: scroll; overflow-y: hidden">tall</div>
      <div aria-label="Short" class="${SCROLLS_DOWN}"><button aria-label="Fits">Fits</button></div>
      <button aria-label="B">B</button>`;
    for (const name of ['Outer', 'Inner', 'Own', 'Across']) {
      Object.defineProperty(named(name), 'scrollHeight', { configurable: true, get: () => 4000 });
      Object.defineProperty(named(name), 'clientHeight', { configurable: true, get: () => 100 });
    }
    named('A').focus();
    const walked: string[] = [];
    for (let i = 0; i < 7; i++) {
      expect(tab().defaultPrevented).toBe(true);
      walked.push(focusedName() ?? 'nothing');
    }
    expect(walked).toEqual(['Outer', 'Inner', 'Inside', 'Held', 'Across', 'Fits', 'B']);
    const back: string[] = [];
    for (let i = 0; i < 6; i++) {
      tab(true);
      back.push(focusedName() ?? 'nothing');
    }
    expect(back, 'and back').toEqual(['Fits', 'Across', 'Held', 'Inside', 'Inner', 'Outer']);
  });

  it('holds out of the browser’s Tab the scroller whose only control the walk skips (#2823)', async () => {
    // Measured in Chromium 145: with its only control out of Tab's way for the key, the box itself becomes a stop.
    class Edge extends StatefulComponent {
      build(): never {
        const column = new Column(4);
        column.add(control('Last') as never);
        column.add(new Focus(control('Skipped'), null, false, null, null, true) as never);
        return column as never;
      }
    }
    mount(new Edge());
    await nextFrame();
    const box = document.createElement('div');
    box.setAttribute('aria-label', 'Box');
    box.className = SCROLLS_DOWN;
    Object.defineProperty(box, 'scrollHeight', { configurable: true, get: () => 4000 });
    Object.defineProperty(box, 'clientHeight', { configurable: true, get: () => 100 });
    const skipped = named('Skipped').closest('[data-eq-focus]') as HTMLElement;
    skipped.replaceWith(box);
    box.append(skipped);
    named('Last').focus();

    expect(tab().defaultPrevented, 'the page’s last stop leaves to the browser').toBe(false);

    expect(named('Skipped').getAttribute('tabindex')).toBe('-1');
    expect(box.getAttribute('tabindex'), 'the box goes with the control it holds').toBe('-1');
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(box.hasAttribute('tabindex'), 'and is the page’s again after the key').toBe(false);
  });

  it('leaves the way into a frame to the browser when the walk skips a control before it (#2823)', async () => {
    // Focused by a script, a frame goes on from where a press last left it, past its first controls (measured in
    // Chromium 145). The browser's own Tab enters it at its first control, or at its last going back.
    class Around extends StatefulComponent {
      constructor(private readonly drawn: () => unknown[]) {
        super();
      }
      build(): never {
        const column = new Column(4);
        for (const child of this.drawn()) column.add(child as never);
        return column as never;
      }
    }
    const skipped = (name: string) => new Focus(control(name), null, false, null, null, true);
    mount(new Around(() => [control('A'), skipped('Skipped')]));
    const frame = document.createElement('iframe');
    frame.setAttribute('aria-label', 'Frame');
    frame.setAttribute('srcdoc', '<button>Inside</button>');
    document.body.append(frame);
    mount(new Around(() => [skipped('Passed'), control('B')]));
    await nextFrame();
    const focused = vi.spyOn(frame, 'focus');
    const held = () => ['A', 'Skipped', 'Frame', 'Passed', 'B'].filter((name) => named(name).getAttribute('tabindex') === '-1');
    const written = () => ['Skipped', 'Passed'].map((name) => named(name).getAttribute('tabindex'));
    const before = written();

    // What stands past the frame is held out too: a browser that cannot say whether it draws the frame may pass it.
    for (const [from, back] of [['A', false], ['B', true]] as const) {
      named(from).focus();
      const event = tab(back);

      expect(event.defaultPrevented, `the browser's own Tab goes on from ${from}`).toBe(false);
      expect(focusedName(), 'and the driver moves nothing').toBe(from);
      expect(held(), 'only what the walk skips is out of that one Tab').toEqual(['Skipped', 'Passed']);
      await new Promise((resolve) => setTimeout(resolve, 0));
      expect(written(), 'and back in the page after it').toEqual(before);
    }
    expect(focused).not.toHaveBeenCalled();
  });

  it('keeps Tab in a closed loop whose next stop is a frame a stylesheet hides (#2823)', async () => {
    // The browser's own Tab passes a hidden frame, and would go on past the scope, or out of the dialog.
    const skipped = new FocusNode();
    class Loop extends StatefulComponent {
      build(): never {
        const column = new Column(4);
        const inner = new Column(4);
        for (const child of [control('First'), control('A'), new Focus(control('Skipped'), skipped, false, null, null, true)])
          inner.add(child as never);
        column.add(new FocusScope(inner, null, false, null, 'closedLoop') as never);
        column.add(control('D') as never);
        return column as never;
      }
    }
    mount(new Loop());
    await nextFrame();
    const frame = document.createElement('iframe');
    frame.setAttribute('aria-label', 'Frame');
    document.querySelector('[data-eq-focus="scope"]')!.append(frame);
    frame.checkVisibility = () => false;
    // As the browser does with a frame it does not draw.
    const refused = vi.spyOn(frame, 'focus').mockImplementation(() => {});

    named('A').focus();
    expect(tab().defaultPrevented, 'the walk keeps the key').toBe(true);
    expect(refused).toHaveBeenCalled();
    expect(focusedName(), 'and wraps').toBe('First');
    tab(true);
    expect(focusedName(), 'going back too').toBe('A');
  });

  it('focuses a frame reached by a closed loop as an element', () => {
    document.body.innerHTML = `
      <button aria-label="Before">Before</button>
      <div data-eq-trap tabindex="-1"><iframe aria-label="Frame" srcdoc="<p>x</p>"></iframe><button aria-label="Last">Last</button></div>`;
    named('Last').focus();
    const event = tab();
    expect(event.defaultPrevented, 'the loop wraps onto the frame, which the browser’s Tab would not reach').toBe(true);
    expect(focusedName()).toBe('Frame');
  });
});
