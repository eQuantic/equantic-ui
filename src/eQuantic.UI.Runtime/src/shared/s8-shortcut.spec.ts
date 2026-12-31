import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { lowerVisualNode } from './lowering';
import { commitShortcuts, activeShortcuts, chordOf, resetShortcuts, TAKES_KEY_FIRST } from '../dom/shortcuts';
import { keyboardConvention } from '../dom/keyboard';
import { Reconciler } from '../dom/reconciler';
import { photonTheme } from './design-system.generated';
import type { LoweringContext } from './lowering';
import type { AdaptiveNodeValue, AnchoredNode, VisualNodeValue } from './nodes';
import { AdaptiveNode, Shortcut } from './vocabulary';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };
const marker = (): VisualNodeValue =>
  ({
    nodeKind: 'box',
    style: { width: { kind: 'fixed', value: 10 }, height: { kind: 'fixed', value: 10 } },
  }) as unknown as VisualNodeValue;

function shortcut(
  chord: { key: string; modifiers?: number },
  onPressed: () => void,
): VisualNodeValue {
  return {
    nodeKind: 'shortcut',
    child: marker(),
    chord,
    onPressed,
  } as unknown as VisualNodeValue;
}

/**
 * Spec S8 client lowering — the chord id is the C# WebRealizer.ChordId twin, and MOUNTING is the
 * subscription (the pass's declarations replace the live set when it commits).
 */
describe('S8 shortcuts (C# cross-pin)', () => {
  beforeEach(() => resetShortcuts());

  it('marks the child with the chord and leaves the tree shape alone', () => {
    const node = lowerVisualNode(
      shortcut({ key: 'k', modifiers: 4 }, () => {}),
      ctx,
    );
    // Layout-transparent: the CHILD is what lowered — no wrapper element.
    expect(node.tag).toBe('div');
    expect(node.attributes['data-eq-shortcut']).toBe('command+k');
  });

  it("the vocabulary's Shortcut takes its focus scope and enabled as arguments, as the C# constructor does (#2074)", () => {
    const chord = { key: 'Escape' } as never;
    const given = new Shortcut(marker() as never, chord, () => {}, true, false);
    expect(given.focusScoped).toBe(true);
    expect(given.enabled).toBe(false);

    const left = new Shortcut(marker() as never, chord, () => {});
    expect(left.focusScoped).toBe(false);
    expect(left.enabled).toBe(true);
  });

  it('modifiers serialize in the fixed C# order', () => {
    const node = lowerVisualNode(
      shortcut({ key: 'K', modifiers: 4 | 1 }, () => {}),
      ctx,
    );
    expect(node.attributes['data-eq-shortcut']).toBe('command+shift+k');
  });

  it('a bare key needs no modifier prefix', () => {
    const node = lowerVisualNode(
      shortcut({ key: 'Escape' }, () => {}),
      ctx,
    );
    expect(node.attributes['data-eq-shortcut']).toBe('escape');
  });

  it('declarations go live when the pass commits — and unmounting drops them', () => {
    let fired = 0;
    lowerVisualNode(
      shortcut({ key: 'Escape' }, () => fired++),
      ctx,
    );
    commitShortcuts();
    expect(activeShortcuts()).toHaveLength(1);
    activeShortcuts()[0].handler();
    expect(fired).toBe(1);

    // A pass that does NOT re-lower the subtree (the dialog closed) leaves nothing behind.
    commitShortcuts();
    expect(activeShortcuts()).toHaveLength(0);
  });

  it('a chord of one keyboard tradition answers on a host of that tradition alone (#1120)', () => {
    const fired: string[] = [];
    const press = (platform: string, init: KeyboardEventInit): boolean => {
      vi.stubGlobal('navigator', { platform });
      const event = new KeyboardEvent('keydown', { ...init, bubbles: true, cancelable: true });
      window.dispatchEvent(event);
      return event.defaultPrevented;
    };
    const child = new Shortcut(
      marker() as never,
      { key: 'f', modifiers: 4 | 2 } as never,
      () => fired.push('apple'),
      false,
      true,
      'apple',
    );
    lowerVisualNode(
      new Shortcut(
        child as never,
        { key: 'h', modifiers: 4 } as never,
        () => fired.push('standard'),
        false,
        true,
        'standard',
      ) as unknown as VisualNodeValue,
      ctx,
    );
    commitShortcuts();
    try {
      expect(press('Win32', { key: 'h', ctrlKey: true })).toBe(true);
      expect(press('Win32', { key: 'f', ctrlKey: true, altKey: true })).toBe(false);
      expect(press('MacIntel', { key: 'f', metaKey: true, altKey: true })).toBe(true);
      expect(press('MacIntel', { key: 'h', metaKey: true })).toBe(false);
    } finally {
      vi.unstubAllGlobals();
    }
    expect(fired).toEqual(['standard', 'apple']);
  });

  it('a chord that names no tradition answers on both', () => {
    const fired: string[] = [];
    const press = (platform: string): boolean => {
      vi.stubGlobal('navigator', { platform });
      const event = new KeyboardEvent('keydown', {
        key: 'Escape',
        bubbles: true,
        cancelable: true,
      });
      window.dispatchEvent(event);
      return event.defaultPrevented;
    };
    const node = new Shortcut(marker() as never, { key: 'Escape' } as never, () =>
      fired.push('hit'),
    );
    expect(node.convention).toBeNull();
    lowerVisualNode(node as unknown as VisualNodeValue, ctx);
    commitShortcuts();
    try {
      expect(press('Win32')).toBe(true);
      expect(press('MacIntel')).toBe(true);
    } finally {
      vi.unstubAllGlobals();
    }
    expect(fired).toEqual(['hit', 'hit']);
  });

  it.each([
    ['', 'MacIntel', 'apple'],
    ['macOS', '', 'apple'],
    ['Windows', 'MacIntel', 'standard'],
    ['', '', 'standard'],
  ])('a platform told as "%s", then "%s", is of the %s tradition', (hint, platform, tradition) => {
    vi.stubGlobal('navigator', { userAgentData: { platform: hint }, platform });
    try {
      expect(keyboardConvention()).toBe(tradition);
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('command matches ⌘ AND Ctrl — one authored chord, every platform', () => {
    expect(chordOf({ key: 'k', metaKey: true } as KeyboardEvent)).toBe('command+k');
    expect(chordOf({ key: 'k', ctrlKey: true } as KeyboardEvent)).toBe('command+control+k');
    expect(chordOf({ key: 'Escape' } as KeyboardEvent)).toBe('escape');
  });
});

/**
 * The web MOUNTS every arm of an AdaptiveNode and the width shows one; Photon lays out only that
 * one. A binding declared in a hidden arm is mounted and invisible, and before the gate was asked,
 * the LAST declared binding answered at every width — the expanded arm's, because it lowers after
 * the compact one. Measured in Chromium: ⌘F at 700px opened the find bar of the hidden editor.
 *
 * These drive the real window listener with real key events, and ask happy-dom's own matchMedia,
 * so the media condition each gate writes is parsed the way a browser parses it.
 */
describe('S8 shortcuts inside adaptive arms', () => {
  const happyDOM = (
    window as unknown as {
      happyDOM: { setViewport(viewport: { width: number; height: number }): void };
    }
  ).happyDOM;
  const at = (width: number) => happyDOM.setViewport({ width, height: 900 });

  beforeEach(() => resetShortcuts());
  afterEach(() => at(1024));

  const find = (onPressed: () => void) => shortcut({ key: 'f', modifiers: 4 }, onPressed);

  /** An adaptive node as transpiled code makes one: the element engine asks it for the arm it holds. */
  function adaptive(arms: Omit<AdaptiveNodeValue, 'nodeKind'>): VisualNodeValue {
    const { compact, medium, expanded, mediumFrom, expandedFrom } = arms;
    return new AdaptiveNode(
      compact as never,
      (medium ?? null) as never,
      (expanded ?? null) as never,
      mediumFrom,
      expandedFrom,
    ) as unknown as VisualNodeValue;
  }

  /** ⌘F through the window, as a person presses it; the event says whether anyone claimed it. */
  function pressFind(): KeyboardEvent {
    const event = new KeyboardEvent('keydown', { key: 'f', metaKey: true, cancelable: true });
    window.dispatchEvent(event);
    return event;
  }

  function mount(node: VisualNodeValue): void {
    lowerVisualNode(node, ctx);
    commitShortcuts();
  }

  it('the arm the width shows answers the chord, at either width', () => {
    const fired: string[] = [];
    mount(
      adaptive({
        compact: find(() => fired.push('compact')),
        expanded: find(() => fired.push('expanded')),
      }),
    );

    at(700);
    pressFind();
    at(1024);
    pressFind();

    expect(fired).toEqual(['compact', 'expanded']);
  });

  it('a chord only a hidden arm binds is left to the browser', () => {
    const fired: string[] = [];
    mount(adaptive({ compact: marker(), expanded: find(() => fired.push('expanded')) }));

    at(700);
    const event = pressFind();

    expect(fired).toEqual([]);
    expect(event.defaultPrevented).toBe(false);
  });

  it('a middle arm answers only across its own range', () => {
    const fired: string[] = [];
    mount(
      adaptive({
        compact: find(() => fired.push('compact')),
        medium: find(() => fired.push('medium')),
        expanded: find(() => fired.push('expanded')),
      }),
    );

    for (const width of [400, 700, 1200]) {
      at(width);
      pressFind();
    }

    expect(fired).toEqual(['compact', 'medium', 'expanded']);
  });

  it("a design's own threshold moves where the chord changes hands", () => {
    const fired: string[] = [];
    mount(
      adaptive({
        compact: find(() => fired.push('compact')),
        expanded: find(() => fired.push('expanded')),
        expandedFrom: 1024,
      }),
    );

    at(900);
    pressFind();
    at(1024);
    pressFind();

    expect(fired).toEqual(['compact', 'expanded']);
  });

  it('an arm inside an arm answers only while both are shown', () => {
    const fired: string[] = [];
    mount(
      adaptive({
        compact: marker(),
        expanded: adaptive({
          compact: find(() => fired.push('inner compact')),
          expanded: marker(),
          expandedFrom: 1200,
        }),
      }),
    );

    at(700); // outer compact: the inner node is not on screen at all
    pressFind();
    at(1000); // outer expanded, inner compact
    pressFind();
    at(1300); // both expanded
    pressFind();

    expect(fired).toEqual(['inner compact']);
  });

  it("a panel's Escape in a hidden arm does not close it", () => {
    let closed = 0;
    const panel = (): VisualNodeValue =>
      ({
        nodeKind: 'anchored',
        anchor: marker(),
        panel: marker(),
        open: true,
        onDismiss: () => closed++,
      }) as AnchoredNode as unknown as VisualNodeValue;
    mount(adaptive({ compact: panel(), expanded: marker() }));

    at(1024);
    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', cancelable: true }));
    at(700);
    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', cancelable: true }));

    expect(closed).toBe(1);
  });

  it('a binding outside every arm answers at any width', () => {
    let fired = 0;
    mount(find(() => fired++));

    at(400);
    pressFind();
    at(1400);
    pressFind();

    expect(fired).toBe(2);
  });
});

/**
 * A FOCUS-SCOPED shortcut is its subtree's own (C# `Shortcut.FocusScoped`, twin of
 * PhotonHost.FocusIsWithin): of two that claim one chord, the one holding the keyboard answers, and
 * with the keyboard in neither the browser keeps the key. Page-wide, the last one mounted answered
 * wherever the keyboard was: F7 typed in the first code diff of a page stepped the second.
 */
describe('S8 focus-scoped shortcuts', () => {
  beforeEach(() => resetShortcuts());

  function scoped(label: string, onPressed: () => void): VisualNodeValue {
    return {
      nodeKind: 'shortcut',
      child: { nodeKind: 'pressable', child: marker(), onPressed: () => {}, label },
      chord: { key: 'F7' },
      onPressed,
      focusScoped: true,
    } as unknown as VisualNodeValue;
  }

  function pressF7(): KeyboardEvent {
    const event = new KeyboardEvent('keydown', { key: 'F7', cancelable: true });
    window.dispatchEvent(event);
    return event;
  }

  it('answers for the subtree the keyboard is in, and leaves the key alone outside every one', () => {
    const fired: string[] = [];
    const parent = document.createElement('div');
    document.body.appendChild(parent);
    try {
      const column = {
        nodeKind: 'column',
        children: [scoped('first', () => fired.push('first')), scoped('second', () => fired.push('second'))],
      } as unknown as VisualNodeValue;
      new Reconciler().reconcile(parent, null, lowerVisualNode(column, ctx));
      commitShortcuts();
      const scopes = [...parent.querySelectorAll<HTMLElement>('[data-eq-focus-scope]')];
      expect(scopes).toHaveLength(2);

      expect(pressF7().defaultPrevented).toBe(false);
      scopes[0].focus();
      expect(pressF7().defaultPrevented).toBe(true);
      scopes[1].focus();
      pressF7();

      expect(fired).toEqual(['first', 'second']);
    } finally {
      parent.remove();
    }
  });
});

/**
 * A shortcut that is not ENABLED (C# `Shortcut.Enabled`) stays in the tree and binds nothing: no
 * marker, no declaration, and the key goes on to the binding around it. A find bar's Escape is one,
 * live only while the bar is open, so a dialog around the editor keeps its own Escape (#457).
 */
describe('S8 shortcuts that are not enabled', () => {
  beforeEach(() => resetShortcuts());

  it('binds nothing and leaves the chord to the binding around it', () => {
    const fired: string[] = [];
    const parent = document.createElement('div');
    document.body.appendChild(parent);
    try {
      const inner = {
        nodeKind: 'shortcut',
        child: marker(),
        chord: { key: 'Escape' },
        onPressed: () => fired.push('inner'),
        enabled: false,
      } as unknown as VisualNodeValue;
      const outer = {
        nodeKind: 'shortcut',
        child: { nodeKind: 'column', children: [inner] },
        chord: { key: 'Escape' },
        onPressed: () => fired.push('outer'),
      } as unknown as VisualNodeValue;
      new Reconciler().reconcile(parent, null, lowerVisualNode(outer, ctx));
      commitShortcuts();
      expect(parent.querySelectorAll('[data-eq-shortcut="escape"]')).toHaveLength(1);

      const event = new KeyboardEvent('keydown', { key: 'Escape', cancelable: true });
      window.dispatchEvent(event);

      expect(event.defaultPrevented).toBe(true);
      expect(fired).toEqual(['outer']);
    } finally {
      parent.remove();
    }
  });
});

/**
 * Of two NESTED shortcuts of one chord, the inner one answers (C# twin:
 * S8ShortcutNativeTests.OfTwoNestedBindings_TheInnerOneAnswers): a component's own Escape inside a
 * dialog closes what the component opened before the dialog closes. The web listed the inner binding
 * first, since a shortcut declared after its child lowered, so the LIFO walk reached the dialog's
 * (#457).
 */
describe('S8 nested shortcuts', () => {
  beforeEach(() => resetShortcuts());

  it('lets the inner of two nested bindings of one chord answer, as Photon does', () => {
    const fired: string[] = [];
    const parent = document.createElement('div');
    document.body.appendChild(parent);
    try {
      const inner = {
        nodeKind: 'shortcut',
        child: marker(),
        chord: { key: 'Escape' },
        onPressed: () => fired.push('inner'),
      } as unknown as VisualNodeValue;
      const dialog = {
        nodeKind: 'shortcut',
        child: { nodeKind: 'column', children: [inner] },
        chord: { key: 'Escape' },
        onPressed: () => fired.push('dialog'),
      } as unknown as VisualNodeValue;
      new Reconciler().reconcile(parent, null, lowerVisualNode(dialog, ctx));
      commitShortcuts();

      expect(activeShortcuts()).toHaveLength(2);
      window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', cancelable: true }));

      expect(fired).toEqual(['inner']);
    } finally {
      parent.remove();
    }
  });
});

/**
 * A binding waits for the focus that takes its key first (#1181; C# twin: PhotonHost.KeyDown, which asks
 * the code or sheet surface the keyboard is in before it fires a binding of Escape). The focus is asked
 * with an event of the runtime's own, which it cancels to keep the key: a dialog's Escape then reaches the
 * element's own keydown, and the dialog stays open.
 */
describe('S8 shortcuts the focus takes first', () => {
  beforeEach(() => resetShortcuts());

  it('fires only when the focus does not take the key first', () => {
    const fired: string[] = [];
    const parent = document.createElement('div');
    document.body.appendChild(parent);
    try {
      let takes = true;
      const field = {
        nodeKind: 'pressable',
        child: marker(),
        onPressed: () => {},
        label: 'field',
      } as unknown as VisualNodeValue;
      const dialog = {
        nodeKind: 'shortcut',
        child: { nodeKind: 'column', children: [field] },
        chord: { key: 'Escape' },
        onPressed: () => fired.push('dialog'),
      } as unknown as VisualNodeValue;
      new Reconciler().reconcile(parent, null, lowerVisualNode(dialog, ctx));
      commitShortcuts();
      const focus = parent.querySelector<HTMLElement>('[aria-label="field"]')!;
      focus.addEventListener(TAKES_KEY_FIRST, (asked) => {
        if (takes) asked.preventDefault();
      });
      const heard: boolean[] = [];
      focus.addEventListener('keydown', (event) => heard.push(event.defaultPrevented));
      focus.focus();
      const escape = () => {
        const event = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true });
        focus.dispatchEvent(event);
        return event;
      };

      expect(escape().defaultPrevented, 'a key the focus takes is not cancelled for it').toBe(false);
      expect(fired, 'the dialog waits for the focus').toEqual([]);
      expect(heard, "the focus's own keydown hears the key").toEqual([false]);

      takes = false;
      expect(escape().defaultPrevented).toBe(true);
      expect(fired, 'a key the focus lets go is the binding').toEqual(['dialog']);
      expect(heard, 'cancelled on its way down, by the binding').toEqual([false, true]);
    } finally {
      parent.remove();
    }
  });
});

/**
 * A chord names the KEY, whatever Option makes it type (#2629). The presses are what a Mac reports: the characters are
 * the layouts' own, read with UCKeyTranslate, and `keyCode` is what Chromium, WebKit and Gecko answer for them.
 */
describe('a chord with Option on an Apple keyboard (#2629)', () => {
  const COMMAND_OPTION = 4 | 2;
  const on = (platform: string) => vi.stubGlobal('navigator', { platform });

  beforeEach(() => {
    resetShortcuts();
    document.body.innerHTML = '';
    on('MacIntel');
  });
  afterEach(() => vi.unstubAllGlobals());

  /** Declares each chord and answers the keys of the ones a press reached, and whether the browser kept the press. */
  function press(chords: { key: string; modifiers: number }[], init: KeyboardEventInit, target: EventTarget = window) {
    const heard: string[] = [];
    for (const chord of chords) lowerVisualNode(shortcut(chord, () => heard.push(chord.key)), ctx);
    commitShortcuts();
    const event = new KeyboardEvent('keydown', { bubbles: true, cancelable: true, altKey: true, ...init });
    target.dispatchEvent(event);
    return { heard, kept: !event.defaultPrevented };
  }
  const chord = (key: string, modifiers = COMMAND_OPTION) => ({ key, modifiers });

  it.each([
    ['c', 'ç', 'KeyC', 67],
    ['w', '∑', 'KeyW', 87],
    ['r', '®', 'KeyR', 82],
    ['f', 'ƒ', 'KeyF', 70],
    ['[', '“', 'BracketLeft', 219],
    [']', '‘', 'BracketRight', 221],
  ])('⌥⌘%s answers its chord where Option types %s', (key, typed, code, keyCode) => {
    expect(press([chord(key)], { key: typed, code, keyCode, metaKey: true })).toEqual({ heard: [key], kept: false });
  });

  it('the A of an AZERTY keyboard is A, though its code is KeyQ', () => {
    const typed = { key: 'æ', code: 'KeyQ', keyCode: 65, metaKey: true };
    expect(press([chord('a'), chord('q')], typed).heard).toEqual(['a']);
  });

  // Read with UCKeyTranslate on each layout; `keyCode` is what Chromium answers for the press.
  it.each([
    ['the comma', '<', { key: '≤', code: 'IntlBackslash', keyCode: 188 }, ','],
    ['the bracket', 'the Ü of a German keyboard', { key: '•', code: 'BracketLeft', keyCode: 219 }, '['],
    ['the hyphen', 'the ß of a German keyboard', { key: '¿', code: 'Minus', keyCode: 189 }, '-'],
    ['the equals sign', 'the + of a German keyboard', { key: '±', code: 'BracketRight', keyCode: 187 }, '='],
    ['the hyphen', 'the ) of an AZERTY keyboard', { key: '}', code: 'Minus', keyCode: 189 }, '-'],
  ])('%s does not answer to %s, which the browser gives its number', (_, __, typed, key) => {
    expect(press([chord(key)], { ...typed, metaKey: true })).toEqual({ heard: [], kept: true });
  });

  it.each([
    ['Semicolon', '…', 59, ';'],
    ['Equal', '≠', 61, '='],
    ['Minus', '–', 173, '-'],
    ['Backquote', 'Dead', 192, '`'],
  ])('%s is named whatever number the engine gives it: Firefox answers its own', (code, typed, keyCode, key) => {
    expect(press([chord(key)], { key: typed, code, keyCode, metaKey: true })).toEqual({ heard: [key], kept: false });
  });

  it('a digit of an AZERTY keyboard is the digit, and Space is Space', () => {
    expect(press([chord('2')], { key: 'ë', code: 'Digit2', keyCode: 50, metaKey: true }).heard).toEqual(['2']);
    resetShortcuts();
    expect(press([chord(' ')], { key: '\u00a0', code: 'Space', keyCode: 32, metaKey: true }).heard).toEqual([' ']);
  });

  it('a key the layout types WITH Option keeps its chord, and the character typed is asked first', () => {
    const germanBracket = { key: '[', code: 'Digit5', keyCode: 53, metaKey: true };
    expect(press([chord('[')], germanBracket).heard).toEqual(['[']);
    resetShortcuts();
    // The digit's chord is declared last, which wins between two chords of ONE key.
    expect(press([chord('['), chord('5')], germanBracket).heard).toEqual(['[']);
    resetShortcuts();
    expect(press([chord('5')], germanBracket).heard).toEqual(['5']);
  });

  it('AltGr on Windows is Ctrl and Alt together, and fires no chord by the key it stands on', () => {
    on('Win32');
    const altGrC = { key: 'ć', code: 'KeyC', keyCode: 67, ctrlKey: true };
    expect(press([chord('c')], altGrC)).toEqual({ heard: [], kept: true });
  });

  it('Option alone types into a field, and answers its chord everywhere else', () => {
    const polishA = { key: 'ą', code: 'KeyA', keyCode: 65 };
    for (const tag of ['input', 'textarea']) {
      resetShortcuts();
      const field = document.body.appendChild(document.createElement(tag));
      expect(press([chord('a', 2)], polishA, field), tag).toEqual({ heard: [], kept: true });
    }
    resetShortcuts();
    expect(press([chord('a', 2)], polishA)).toEqual({ heard: ['a'], kept: false });
  });
});
