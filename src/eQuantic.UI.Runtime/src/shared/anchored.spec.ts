import { beforeEach, describe, expect, it } from 'vitest';
import { lowerVisualNode } from './lowering';
import { activeShortcuts, commitShortcuts, resetShortcuts } from '../dom/shortcuts';
import type { LoweringContext } from './lowering';
import { photonTheme } from './design-system.generated';
import type { AnchoredNode, VisualNodeValue } from './nodes';
import { StyleChannels } from './value-types';
import './code-surface-node';
import { CodeEditorController } from './components/CodeEditorController';
import { EscapeHatchPage, StatelessComponent } from '../core/component';
import { HtmlElement, type HtmlNode } from '../core/types';
import { VisualNodeComponent } from './visual-node-component';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

/** Wave 3 anchored overlay — the LITERAL class strings the C# AnchoredRealizerTests pin. */

const text = { nodeKind: 'text', content: 't', role: 'label' };

function anchored(extra: Partial<AnchoredNode> = {}): AnchoredNode {
  return {
    nodeKind: 'anchored',
    anchor: text,
    panel: { nodeKind: 'text', content: 'p', role: 'label' },
    ...extra,
  } as AnchoredNode;
}

describe('anchored lowering (C# cross-pin)', () => {
  it('closed lowers host + anchor only', () => {
    const host = lowerVisualNode(anchored(), ctx);
    expect(host.attributes['class']).toBe('eq-anchorhost');
    expect(host.children).toHaveLength(1);
  });

  it('open adds the placement panel with the gap margin', () => {
    const host = lowerVisualNode(anchored({ open: true, placement: 'bottomEnd' }), ctx);
    expect(host.children).toHaveLength(2);
    const panel = host.children[host.children.length - 1] as {
      attributes: Record<string, string>;
    };
    expect(panel.attributes['class']).toMatch(/^eq-anchor-panel eq-anchor-b-end /);
  });

  it('top placement rides margin-bottom', () => {
    const host = lowerVisualNode(anchored({ open: true, placement: 'topStart', gap: 8 }), ctx);
    const panel = host.children[host.children.length - 1] as {
      attributes: Record<string, string>;
    };
    expect(panel.attributes['class']).toMatch(/^eq-anchor-panel eq-anchor-t-start /);
  });

  it('dismissible gets a REAL scrim pressable before the panel', () => {
    let dismissed = false;
    const host = lowerVisualNode(
      anchored({ open: true, onDismiss: () => (dismissed = true) }),
      ctx,
    );
    expect(host.children).toHaveLength(3);
    const scrim = host.children[1] as {
      tag: string;
      attributes: Record<string, string>;
      events: Record<string, () => void>;
    };
    expect(scrim.tag).toBe('button');
    expect(scrim.attributes['class']).toMatch(/^eq-pressable /);
    expect(scrim.attributes['class']).toMatch(/ eq-anchor-scrim$/);
    scrim.events['click']();
    expect(dismissed).toBe(true);
  });

  it('matchAnchorWidth adds the match class', () => {
    const host = lowerVisualNode(anchored({ open: true, matchAnchorWidth: true }), ctx);
    const panel = host.children[host.children.length - 1] as {
      attributes: Record<string, string>;
    };
    expect(panel.attributes['class']).toContain('eq-anchor-match');
  });

  it('openOnHover lowers the reveal host with the panel always present (C# cross-pin)', () => {
    const host = lowerVisualNode(anchored({ openOnHover: true, placement: 'topCenter' }), ctx);
    expect(host.attributes['class']).toBe('eq-anchorhost eq-hoverreveal');
    expect(host.children).toHaveLength(2);
    const panel = host.children[1] as { attributes: Record<string, string> };
    expect(panel.attributes['class']).toMatch(/^eq-anchor-panel eq-anchor-t-center /);
  });
});

/**
 * Escape closes an open panel — the native twin registers the identical binding while it is open.
 * A menu opened with the keyboard has to be closable with it, and the outside-tap scrim is no help
 * to someone who never touched the mouse.
 */
/**
 * An open panel is the web's element above its page and its scrim: a press on it that no control of it takes is the
 * panel's and moves no keyboard, as Photon's panel is (#989). The browser moves the keyboard on a press's `mousedown`,
 * to what it lands on or, on what takes none, to nothing: a field being edited behind the panel would lose its caret,
 * and a formula bar its hint, to a press on a hint's text.
 */
describe('a press on an open anchored panel (#989, C# cross-pin)', () => {
  type Declared = { events: Record<string, (event: Event) => void> };

  /** The panel's own `mousedown`, mounted on a page with the controls a panel may hold. */
  function mounted() {
    const host = lowerVisualNode(anchored({ open: true }), ctx) as unknown as { children: Declared[] };
    const handler = host.children[host.children.length - 1].events['mousedown'];
    expect(handler, 'the panel declares the press it takes').toBeTypeOf('function');
    const panel = document.createElement('div');
    panel.addEventListener('mousedown', handler);
    const padding = panel.appendChild(document.createElement('span'));
    const field = panel.appendChild(document.createElement('input'));
    const button = panel.appendChild(document.createElement('button'));
    const inButton = button.appendChild(document.createElement('span'));
    const stop = panel.appendChild(document.createElement('div'));
    stop.tabIndex = -1;
    const inStop = stop.appendChild(document.createElement('span'));
    // A focusable ancestor ABOVE the panel is not a control of it: the page around holds one often (a tree, a dialog).
    const page = document.createElement('div');
    page.tabIndex = -1;
    page.appendChild(panel);
    document.body.appendChild(page);
    return { padding, field, inButton, inStop, panel };
  }

  const pressed = (on: Element) => {
    const event = new MouseEvent('mousedown', { bubbles: true, cancelable: true });
    on.dispatchEvent(event);
    return event.defaultPrevented;
  };

  it('moves no keyboard where no control of the panel is pressed, whatever stands around the panel', () => {
    const { padding, panel } = mounted();
    expect(pressed(padding), 'a hint\'s text').toBe(true);
    expect(pressed(panel), 'the panel\'s own padding').toBe(true);
  });

  it('leaves a field, a button and a tab stop of the panel to take the keyboard they take', () => {
    const { field, inButton, inStop } = mounted();
    expect(pressed(field), 'a field takes the caret').toBe(false);
    expect(pressed(inButton), 'a button takes the focus').toBe(false);
    expect(pressed(inStop), 'a tab stop inside the panel takes it').toBe(false);
  });
});

describe('tooltip semantics (describesAnchor, C# cross-pin)', () => {
  it('wires role=tooltip + a deterministic id + aria-describedby on the anchor', () => {
    const node = anchored({
      openOnHover: true,
      describesAnchor: true,
      panel: { nodeKind: 'text', content: 'Saves the draft', role: 'caption' } as VisualNodeValue,
    });

    const host = lowerVisualNode(node, ctx)!;
    const anchor = host.children[0];
    const panel = host.children[host.children.length - 1];

    expect(panel.attributes['role']).toBe('tooltip');
    expect(panel.attributes['id']).toMatch(/^eq-tip-/);
    expect(anchor.attributes['aria-describedby']).toBe(panel.attributes['id']);

    // Same text, same id — SSR and hydration must agree without seeing each other.
    const again = lowerVisualNode(node, ctx)!;
    expect(again.children[again.children.length - 1].attributes['id']).toBe(panel.attributes['id']);
  });

  it('a hover panel alone is not a tooltip', () => {
    const host = lowerVisualNode(anchored({ openOnHover: true }), ctx)!;

    expect(host.children[host.children.length - 1].attributes['role']).toBeUndefined();
    expect(host.children[0].attributes['aria-describedby']).toBeUndefined();
  });
});

describe('anchored dismissal by keyboard', () => {
  beforeEach(() => resetShortcuts());

  it('an open dismissible panel declares Escape', () => {
    let closed = 0;
    lowerVisualNode(anchored({ open: true, onDismiss: () => closed++ }), ctx);
    commitShortcuts();

    const escape = activeShortcuts().filter((b) => b.chord === 'escape');
    expect(escape).toHaveLength(1);
    escape[0].handler();
    expect(closed).toBe(1);
  });

  it('a closed one declares nothing', () => {
    lowerVisualNode(anchored({ open: false, onDismiss: () => {} }), ctx);
    commitShortcuts();
    expect(activeShortcuts().filter((b) => b.chord === 'escape')).toHaveLength(0);
  });

  it('and neither does one with nothing to dismiss to', () => {
    lowerVisualNode(anchored({ open: true }), ctx);
    commitShortcuts();
    expect(activeShortcuts().filter((b) => b.chord === 'escape')).toHaveLength(0);
  });

  // A panel with motion stays mounted while closed so its transitions have an element to glide, and a
  // mounted panel that is closed is not on screen: it holds no Escape, as Photon's registers it only while open (#2215).
  it('a closed panel with motion stays mounted and holds no Escape', () => {
    const host = lowerVisualNode(
      anchored({ open: false, onDismiss: () => {}, motion: { channels: StyleChannels.opacity, durationMs: 200 } }),
      ctx,
    )!;
    commitShortcuts();

    expect(host.children.some((child) => child.attributes['class']?.includes('eq-anchor-panel'))).toBe(true);
    expect(activeShortcuts().filter((b) => b.chord === 'escape')).toHaveLength(0);
  });

  // Fading out it is still visible, and its controls take no Tab (C# cross-pin: AnchoredRealizerTests.Motion_…, #2913).
  it('a panel with motion is inert while it is closed, and only then', () => {
    const inert = (open: boolean) =>
      lowerVisualNode(anchored({ open, motion: { channels: StyleChannels.opacity, durationMs: 200 } }), ctx)!.children.find(
        (child) => child.attributes['class']?.includes('eq-anchor-panel'),
      )!.attributes['inert'];

    expect({ closed: inert(false), open: inert(true) }).toEqual({ closed: '', open: undefined });
  });

  it('an open panel closes on Escape beside a closed motion panel after it', () => {
    let first = 0;
    let second = 0;
    const motion = { channels: StyleChannels.opacity, durationMs: 200 };
    lowerVisualNode(
      {
        nodeKind: 'column',
        children: [
          anchored({ open: true, onDismiss: () => first++, motion }),
          anchored({ open: false, onDismiss: () => second++, motion }),
        ],
      } as unknown as VisualNodeValue,
      ctx,
    );
    commitShortcuts();

    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', cancelable: true }));

    expect({ first, second }).toEqual({ first: 1, second: 0 });
  });
});

describe('a listbox anchored to a field (C# cross-pin)', () => {
  type Lowered = { tag: string; attributes: Record<string, string | undefined>; children: Lowered[] };
  const all = (node: Lowered): Lowered[] => [node, ...node.children.flatMap(all)];

  /**
   * The combobox half rides the element the keyboard is in. A field that anchors a listbox (the code
   * editor's go-to field, #1083) keeps the focus in its text control while the arrows walk the list, and a
   * screen reader follows an aria-activedescendant only on the focused element: on the field's shell it
   * heard nothing move.
   */
  it('makes the text control the combobox, not the field around it', () => {
    const field = { nodeKind: 'textEntry', value: '@', label: 'Go to', role: 'bodyL', lines: 1 };
    const host = lowerVisualNode(
      anchored({ anchor: field as unknown as VisualNodeValue, open: true, panelRole: 'listbox', activeIndex: 1 }),
      ctx,
    ) as unknown as Lowered;

    const nodes = all(host);
    const input = nodes.find((node) => node.tag === 'input')!;
    expect(input.attributes['role']).toBe('combobox');
    expect(input.attributes['aria-haspopup']).toBe('listbox');
    expect(input.attributes['aria-controls']).toMatch(/^eq-panel-/);
    expect(input.attributes['aria-activedescendant']).toBe(`${input.attributes['aria-controls']}-1`);
    expect(input.attributes['aria-expanded']).toBe('true');
    expect(nodes.filter((node) => node.attributes['role'] === 'combobox')).toHaveLength(1);

    const closed = all(
      lowerVisualNode(
        anchored({ anchor: field as unknown as VisualNodeValue, open: false, panelRole: 'listbox' }),
        ctx,
      ) as unknown as Lowered,
    ).find((node) => node.tag === 'input')!;
    expect(closed.attributes['aria-expanded']).toBe('false');
  });
});

describe('a listbox anchored around a code surface (#989, C# cross-pin)', () => {
  type Lowered = { tag: string; attributes: Record<string, string | undefined>; children: Lowered[] };
  const all = (node: Lowered): Lowered[] => [node, ...node.children.flatMap(all)];

  /**
   * A formula bar's field is a code surface whose list stands outside its clip, the panel of an anchored listbox
   * around it. The surface's door is a textarea, which HTML allows no role but the textbox it is, so it never takes the
   * combobox role nor the aria-expanded only a combobox takes (axe's aria-allowed-role failed the page on it, #989): it
   * names the panel and points at the active option while the list shows, and says it completes from it, as a code
   * surface's own options make its door say.
   */
  it('keeps the code door a textbox that completes from the list', () => {
    const field = {
      nodeKind: 'codeSurface',
      child: { nodeKind: 'text', content: '=co', role: 'bodyM' },
      model: new CodeEditorController('=co'),
      notes: [],
      label: 'Formula bar',
    };
    const open = all(
      lowerVisualNode(
        anchored({ anchor: field as unknown as VisualNodeValue, open: true, panelRole: 'listbox', activeIndex: 0 }),
        ctx,
      ) as unknown as Lowered,
    );
    const door = open.find((node) => node.tag === 'textarea')!;
    expect(door.attributes['role']).toBeUndefined();
    expect(door.attributes['aria-haspopup']).toBe('listbox');
    expect(door.attributes['aria-expanded']).toBeUndefined();
    expect(door.attributes['aria-controls']).toMatch(/^eq-panel-/);
    expect(door.attributes['aria-activedescendant']).toBe(`${door.attributes['aria-controls']}-0`);
    expect(door.attributes['aria-autocomplete']).toBe('list');
    expect(door.attributes['aria-multiline']).toBe('true');
    // A textbox does not name the list it controls, as a combobox would, so the list carries the field's name (axe:
    // aria-input-field-name).
    const list = open.find((node) => node.attributes['role'] === 'listbox')!;
    expect(list.attributes['id']).toBe(door.attributes['aria-controls']);
    expect(list.attributes['aria-label']).toBe('Formula bar');

    const closed = all(
      lowerVisualNode(
        anchored({ anchor: field as unknown as VisualNodeValue, open: false, panelRole: 'listbox' }),
        ctx,
      ) as unknown as Lowered,
    ).find((node) => node.tag === 'textarea')!;
    expect(closed.attributes['role']).toBeUndefined();
    expect(closed.attributes['aria-expanded']).toBeUndefined();
    expect(closed.attributes['aria-controls']).toBeUndefined();
    expect(closed.attributes['aria-autocomplete']).toBeUndefined();
  });

  it('leaves a code surface no listbox hangs from a multiline textbox', () => {
    const field = { nodeKind: 'codeSurface', child: { nodeKind: 'text', content: 'x', role: 'bodyM' }, model: new CodeEditorController('x'), notes: [] };
    const door = all(lowerVisualNode(field as unknown as VisualNodeValue, ctx) as unknown as Lowered).find((node) => node.tag === 'textarea')!;
    expect(door.attributes['role']).toBeUndefined();
    expect(door.attributes['aria-multiline']).toBe('true');
  });
});

// C# cross-pin: AnchoredRealizerTests.APanelsId_…, which writes the same two literals.
describe("a panel's id (#2913)", () => {
  const panel = () =>
    anchored({ panelRole: 'dialog', motion: { channels: StyleChannels.opacity, durationMs: 200 } });
  const idsIn = (page: { mount(at: HTMLElement): void }): string[] => {
    const at = document.createElement('div');
    page.mount(at);
    return [...at.querySelectorAll('.eq-anchor-panel')].map((drawn) => drawn.id);
  };

  it('is told from the panel at the same place of another bridge of the page', () => {
    class Host extends HtmlElement {
      render(): HtmlNode {
        const bridges = [panel(), panel()].map((node) => new VisualNodeComponent(node as never).render());
        return { tag: 'div', attributes: {}, events: {}, children: bridges };
      }
    }

    expect(idsIn(new EscapeHatchPage(new Host()))).toEqual(['eq-panel-ztntfp', 'eq-panel-3f53u4']);
  });

  it("is the first tree's in a page a component is the whole tree of", () => {
    class Inner extends StatelessComponent {
      build(): VisualNodeValue {
        return panel() as unknown as VisualNodeValue;
      }
    }
    class Page extends StatelessComponent {
      build(): VisualNodeValue {
        return new Inner() as unknown as VisualNodeValue;
      }
    }

    expect(idsIn(new Page())).toEqual(['eq-panel-ztntfp']);
  });
});

// C# cross-pin: AnchoredRealizerTests.APanelsId_…, which writes the same two literals.
describe("a panel's id (#2913)", () => {
  const panel = () =>
    anchored({ panelRole: 'dialog', motion: { channels: StyleChannels.opacity, durationMs: 200 } });
  const idsIn = (page: { mount(at: HTMLElement): void }): string[] => {
    const at = document.createElement('div');
    page.mount(at);
    return [...at.querySelectorAll('.eq-anchor-panel')].map((drawn) => drawn.id);
  };

  it('is told from the panel at the same place of another bridge of the page', () => {
    class Host extends HtmlElement {
      render(): HtmlNode {
        const bridges = [panel(), panel()].map((node) => new VisualNodeComponent(node as never).render());
        return { tag: 'div', attributes: {}, events: {}, children: bridges };
      }
    }

    expect(idsIn(new EscapeHatchPage(new Host()))).toEqual(['eq-panel-ztntfp', 'eq-panel-3f53u4']);
  });

  it("is the first tree's in a page a component is the whole tree of", () => {
    class Inner extends StatelessComponent {
      build(): VisualNodeValue {
        return panel() as unknown as VisualNodeValue;
      }
    }
    class Page extends StatelessComponent {
      build(): VisualNodeValue {
        return new Inner() as unknown as VisualNodeValue;
      }
    }

    expect(idsIn(new Page())).toEqual(['eq-panel-ztntfp']);
  });
});
