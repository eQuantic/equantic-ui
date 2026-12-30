import { TypeScale } from './value-types';
/**
 * Text input end to end (spec B9/B10, REAL eqc output): typing into the real <input> drives the
 * CONTROLLED loop — onChanged → app setState → rebuild → the positional reconciler retains the
 * TextInput instance while adoptConfig carries the fresh value in — and focus/blur drive the
 * component's INTERNAL state (2dp Primary border, padding compensation). The clear button routes ""
 * through onChanged. Cross-pins the C# TextInputRealizerTests byte-for-byte on the primitive.
 */

import type { HtmlNode } from '../core/types';
import { effectiveStyle, hashDeclaration } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
// A theme colour is read through its variable, whose fallback is its Standard pair (#1951).
import { standardTokenValue } from './css-values';
import { setPhotonTheme } from './photon-context';
import type { AutofillValue, TextEntryKindValue } from './enums.generated';
import { Column, Text, TextEntry } from './vocabulary';
import { Focus } from './focus-nodes';
import { TextInput } from './components/TextInput';
import { SearchField } from './components/SearchField';
import { UI$textInput } from './components/UI$textInput';

setPhotonTheme(photonTheme);

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

const lower = (node: unknown) =>
  lowerVisualNode(node as never, {
    textPrimary: photonTheme.textPrimary,
    componentContext: { theme: photonTheme, typeScale: TypeScale.none },
  });

/** The entry now lowers inside the stable .eq-field shell \u2014 input first, sr-only twin second. */
const entryParts = (host: HtmlNode) => ({
  input: host.children[0]!,
  description: host.children[1]!,
});

describe('text entry primitive (C# cross-pin)', () => {
  it('the accessible name is the Label, never the placeholder', () => {
    const entry = new TextEntry('', null, 'Recipient', 'name@host');
    const { input } = entryParts(lower(entry) as HtmlNode);
    expect(input.attributes['aria-label']).toBe('Recipient');

    const hintOnly = new TextEntry('', null, null, 'Search');
    const { input: bare } = entryParts(lower(hintOnly) as HtmlNode);
    expect(bare.attributes['aria-label']).toBeUndefined();
    expect(bare.attributes['placeholder']).toBe('Search');
  });

  it('lowers to the real chrome-less input inside the stable field shell', () => {
    const node = lower(new TextEntry('ana@equantic', null, null, 'you@company.com'));

    expect(node.tag).toBe('div');
    expect(node.attributes['class']).toMatch(/^eq-field(?: |$)/);
    expect(node.children).toHaveLength(2);

    const { input, description } = entryParts(node as HtmlNode);
    expect(input.tag).toBe('input');
    expect(input.attributes['class']).toMatch(/^eq-entry eq-type-bodyl(?: |$)/);
    expect(input.attributes['type']).toBe('text');
    expect(input.attributes['value']).toBe('ana@equantic');
    expect(input.attributes['placeholder']).toBe('you@company.com');
    expect(effectiveStyle(input)).toBe(
      // No `font-family` here on purpose: the UA's own font for a form control is overridden by
      // `.eq-entry.eq-type-*` in the sheet, so it never competes with the face a theme cut the
      // ROLE in. It used to be inline, and inline won.
      `background: none; border: none; color: inherit; ` +
        `padding: 0; pointer-events: auto; width: 100%`,
    );

    // The twin is present (and empty) even without a description, so a later error swap
    // changes attributes instead of replacing the <input> and dropping focus.
    expect(description.tag).toBe('span');
    expect(description.attributes['class']).toMatch(/^eq-desc(?: |$)/);
    // Hidden, and no live region: the component's own message line is that (#1332).
    expect(description.attributes['hidden']).toBe('');
    expect(description.attributes['aria-live']).toBeUndefined();
    expect(description.attributes['id']).toBeUndefined();
    expect(input.attributes['aria-describedby']).toBeUndefined();
  });

  it('a description is associated by hashed id, hidden from the page (C# twin byte-for-byte)', () => {
    const node = lower(new TextEntry('', null, null, null, false, false, 'We never share it.'));
    const { input, description } = entryParts(node as HtmlNode);

    const id = `eq-desc-${hashDeclaration('We never share it.')}`;
    expect(description.attributes['id']).toBe(id);
    expect(input.attributes['aria-describedby']).toBe(id);
    expect(description.children[0]?.textContent).toBe('We never share it.');
    expect(input.attributes['aria-invalid']).toBeUndefined();
  });

  it('invalid is a state, never worded into the name', () => {
    const node = lower(new TextEntry('nope', null, 'Email', null, false, false, null, true));
    const { input } = entryParts(node as HtmlNode);
    expect(input.attributes['aria-invalid']).toBe('true');
    expect(input.attributes['aria-label']).toBe('Email');
  });

  it('several lines lower to a textarea carrying the value as content', () => {
    const node = lower(
      new TextEntry(
        'Tell us about the project',
        null,
        null,
        'Describe your request\u2026',
        false,
        false,
        null,
        false,
        null,
        'text',
        null,
        'bodyL',
        false,
        5,
      ),
    );

    const { input: textarea } = entryParts(node as HtmlNode);
    expect(textarea.tag).toBe('textarea');
    expect(textarea.attributes['rows']).toBe('5');
    expect(textarea.attributes['value']).toBeUndefined();
    expect(textarea.children[0]?.textContent).toBe('Tell us about the project');
    expect(effectiveStyle(textarea)).toContain('resize: vertical');
  });

  // C# twin: EntryLinesTests — Enter writes a line on Photon too, and the chord submits (#2925).
  it.each([
    ['one line', 1, {}, 1, false],
    ['several lines', 3, {}, 0, false],
    ['several lines, with Shift', 3, { shiftKey: true }, 0, false],
    ['several lines, with Ctrl', 3, { ctrlKey: true }, 1, true],
    ['several lines, with ⌘', 3, { metaKey: true }, 1, true],
  ])('Enter in a field of %s', (_, lines, held, submitted, claimed) => {
    let times = 0;
    const { input } = entryParts(
      lower(
        new TextEntry('a', null, null, null, false, false, null, false, () => times++, 'text', null, null, false, lines),
      ) as HtmlNode,
    );
    const event = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, ...held });
    (input.events['keydown'] as unknown as (event: KeyboardEvent) => void)(event);
    expect(times).toBe(submitted);
    expect(event.defaultPrevented, 'a line is written unless the field claims the key').toBe(claimed);
  });

  it('the chord writes nothing in several lines that submit nowhere, and one line hears no key', () => {
    const { input } = entryParts(
      lower(new TextEntry('a', null, null, null, false, false, null, false, null, 'text', null, null, false, 3)) as HtmlNode,
    );
    const event = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, ctrlKey: true });
    (input.events['keydown'] as unknown as (event: KeyboardEvent) => void)(event);
    expect(event.defaultPrevented).toBe(true);
    expect(entryParts(lower(new TextEntry('a')) as HtmlNode).input.events['keydown']).toBeUndefined();
  });

  it('obscure maps to type=password; disabled drops the handlers', () => {
    const { input: password } = entryParts(
      lower(new TextEntry('secret', null, null, null, false, true)) as HtmlNode,
    );
    expect(password.attributes['type']).toBe('password');

    const { input: disabled } = entryParts(
      lower(new TextEntry('x', () => {}, null, null, true)) as HtmlNode,
    );
    expect(disabled.attributes['disabled']).toBe('');
    expect(Object.keys(disabled.events)).toHaveLength(0);
  });

  // C# twin: TextEntryKindRealizerTests — each kind's keyboard, autofill and that a value is no prose (#1761).
  it.each([
    ['email', 'text', 'email', 'email'],
    ['phone', 'tel', 'tel', 'tel'],
    ['url', 'text', 'url', 'url'],
    ['number', 'text', 'numeric', undefined],
    ['decimal', 'text', 'decimal', undefined],
    // No inputmode opens a pad with a minus on an iPhone: a signed number asks for the text keyboard (#2077).
    ['signedNumber', 'text', 'text', undefined],
    ['signedDecimal', 'text', 'text', undefined],
  ] as const)('a %s entry opens its keyboard and offers its autofill', (kind, type, mode, autofill) => {
    const { input } = entryParts(lower(new TextEntry('', null, null, null, false, false, null, false, null, kind)) as HtmlNode);
    expect(input.attributes['type']).toBe(type);
    expect(input.attributes['inputmode']).toBe(mode);
    expect(input.attributes['autocomplete']).toBe(autofill);
    expect(input.attributes['spellcheck']).toBe('false');
    expect(input.attributes['autocapitalize']).toBe('none');
    // Safari autocorrects, and offers words over the keyboard, until it reads off (#2115).
    expect(input.attributes['autocorrect']).toBe('off');
  });

  it('a text entry says nothing of a kind, an obscured number keeps the digits, and a multi-line one is prose', () => {
    const { input: text } = entryParts(lower(new TextEntry('hello')) as HtmlNode);
    expect(Object.keys(text.attributes)).not.toContain('inputmode');
    expect(Object.keys(text.attributes)).not.toContain('spellcheck');
    expect(Object.keys(text.attributes)).not.toContain('autocorrect');

    const { input: pin } = entryParts(lower(new TextEntry('', null, null, null, false, true, null, false, null, 'number')) as HtmlNode);
    expect(pin.attributes['type']).toBe('password');
    expect(pin.attributes['inputmode']).toBe('numeric');
    const { input: phone } = entryParts(lower(new TextEntry('', null, null, null, false, true, null, false, null, 'phone')) as HtmlNode);
    expect(phone.attributes['autocomplete']).toBeUndefined();

    const { input: area } = entryParts(lower(new TextEntry('', null, null, null, false, false, null, false, null, 'email', null, 'bodyL', false, 3)) as HtmlNode);
    expect(area.tag).toBe('textarea');
    expect(Object.keys(area.attributes)).not.toContain('inputmode');
  });

  // C# twin: TextEntryKindRealizerTests — what a field names, in HTML's own words (#1762).
  const named = (autofill: AutofillValue | null, kind: TextEntryKindValue = 'text', obscure = false, lines = 1) =>
    entryParts(
      lower(
        new TextEntry('', null, null, null, false, obscure, null, false, null, kind, null, 'bodyL', false, lines, true, false, autofill),
      ) as HtmlNode,
    ).input;

  it.each([
    ['none', 'off'],
    ['name', 'name'],
    ['givenName', 'given-name'],
    ['familyName', 'family-name'],
    ['organization', 'organization'],
    ['jobTitle', 'organization-title'],
    ['email', 'email'],
    ['phone', 'tel'],
    ['url', 'url'],
    ['username', 'username'],
    ['currentPassword', 'current-password'],
    ['newPassword', 'new-password'],
    ['oneTimeCode', 'one-time-code'],
    ['streetAddress', 'street-address'],
    ['streetAddressLine1', 'address-line1'],
    ['streetAddressLine2', 'address-line2'],
    ['city', 'address-level2'],
    ['region', 'address-level1'],
    ['postalCode', 'postal-code'],
    ['country', 'country-name'],
    ['creditCardName', 'cc-name'],
    ['creditCardNumber', 'cc-number'],
    ['creditCardExpiration', 'cc-exp'],
    ['creditCardSecurityCode', 'cc-csc'],
    ['birthday', 'bday'],
  ] as const)('a field that asks for %s says %s, and nothing else moves', (autofill, word) => {
    const { autocomplete, ...rest } = named(autofill).attributes;
    expect(autocomplete).toBe(word);
    expect(rest).toEqual(named(null).attributes);
  });

  it('what a field names wins over its kind, and stands in a hidden field and in one of several lines', () => {
    expect(named('username', 'email').attributes).toMatchObject({ autocomplete: 'username', inputmode: 'email' });
    expect(named('none', 'email').attributes['autocomplete']).toBe('off');
    expect(named('currentPassword', 'text', true).attributes).toMatchObject({ type: 'password', autocomplete: 'current-password' });
    const area = named('streetAddress', 'text', false, 3);
    expect(area.tag).toBe('textarea');
    expect(area.attributes['autocomplete']).toBe('street-address');
    expect(Object.keys(area.attributes)).not.toContain('spellcheck');
  });
});

describe('an autofocused entry of a kind (#1761)', () => {
  // The reason the kind is the keyboard's and never the type's: `type="email"` refuses the selection API the
  // focus manager's driver places an autofocused entry's caret with. Measured here on the element the browser makes.
  it('puts its caret at the end without throwing', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    class Host extends StatefulComponent {
      override build(): never {
        return new Focus(new TextEntry('a@b', () => {}, null, null, false, false, null, false, null, 'email'), null, true) as never;
      }
    }
    new Host().mount(container);
    await nextFrame();
    const input = container.querySelector('input')!;
    expect(input.selectionStart).toBe(3);
    const email = document.createElement('input');
    email.type = 'email';
    expect(() => email.setSelectionRange(0, 0)).toThrow();
    container.remove();
  });
});

/** The controlled-form host: app state echoes what the field reports. */
class FormHost extends StatefulComponent {
  email = '';

  build(): Column {
    const column = new Column(8);
    column.add(
      new TextInput(
        this.email,
        (value: string) => this.setState(() => (this.email = value)),
        new Text('Email'),
      ) as never,
    );
    column.add(new Text(`echo:${this.email}`, 'caption'));
    return column as never;
  }
}

/** A sign-in's code field: it answers a submit by clearing itself, as a refused code does (#1026). */
class CodeHost extends StatefulComponent {
  code = '';

  constructor(private readonly lines: number) {
    super();
  }

  override build(): never {
    return new TextEntry(
      this.code,
      (value: string) => this.setState(() => (this.code = value)),
      null,
      null,
      false,
      false,
      null,
      false,
      () => this.setState(() => (this.code = '')),
      'text',
      null,
      'bodyL',
      false,
      this.lines,
    ) as never;
  }
}

/** A field with no handler: nothing owns its value but the person typing in it. */
class UncontrolledHost extends StatefulComponent {
  private ticks = 0;

  tick(): void {
    this.setState(() => this.ticks++);
  }

  override build(): never {
    return new TextEntry('') as never;
  }
}

describe('an entry that selects on focus (#2219)', () => {
  /** The entry's handlers, run against a real input the way the browser delivers focus, a press and a blur. */
  const entryOf = (selectOnFocus: boolean) => {
    const entry = new TextEntry(
      'rename me',
      null,
      null,
      null,
      false,
      false,
      null,
      false,
      null,
      'text',
      null,
      'bodyL',
      selectOnFocus,
    );
    const { input: lowered } = entryParts(lower(entry) as HtmlNode);
    const element = document.createElement('input');
    element.value = 'rename me';
    const fire = (type: string) =>
      (lowered.events[type] as unknown as ((event: unknown) => void) | undefined)?.({ type, target: element });
    return { element, fire, lowered };
  };

  it('selects all when the keyboard brings the focus back after a press made while it was held', () => {
    const { element, fire } = entryOf(true);

    // A press inside an entry that already holds the focus: no `focus` follows it.
    fire('pointerdown');
    // The focus leaves, and Tab brings it back with no render between.
    fire('blur');
    element.setSelectionRange(3, 3);
    fire('focus');

    expect([element.selectionStart, element.selectionEnd]).toEqual([0, 'rename me'.length]);
  });

  it('keeps the caret where a press put it when the press is what brought the focus', () => {
    const { element, fire } = entryOf(true);

    fire('pointerdown');
    element.setSelectionRange(3, 3);
    fire('focus');

    expect([element.selectionStart, element.selectionEnd]).toEqual([3, 3]);
  });

  it('hears the focus only when it selects on it: whether the field has it is the Focus around it (#1900)', () => {
    const { lowered } = entryOf(false);

    for (const type of ['pointerdown', 'focus', 'blur']) expect(lowered.events[type], type).toBeUndefined();
  });
});

describe('A field shows what the page holds (#1026)', () => {
  const type = (control: HTMLInputElement | HTMLTextAreaElement, text: string): void => {
    control.value = text;
    control.dispatchEvent(new Event('input', { bubbles: true }));
  };
  const enter = (control: Element, ctrlKey = false): void => {
    control.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', ctrlKey, bubbles: true }));
  };

  it('a reset in the same render as the typing clears what was typed', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    new CodeHost(1).mount(container);

    const input = container.querySelector('input')!;
    type(input, '123456');
    enter(input); // before the next frame: both land in one render, and the page held '' twice

    await nextFrame();
    expect(container.querySelector('input')!.value).toBe('');

    container.remove();
  });

  it('a multiline field clears too, whose value is no attribute at all', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    new CodeHost(3).mount(container);

    const area = container.querySelector('textarea')!;
    type(area, 'line one');
    await nextFrame();
    expect(container.querySelector('textarea')!.value).toBe('line one');

    enter(area, true); // Enter alone is a line of the text (#2925)
    await nextFrame();
    expect(container.querySelector('textarea')!.value).toBe('');

    container.remove();
  });

  it('a field with no handler keeps what the person typed through a render', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    const host = new UncontrolledHost();
    host.mount(container);

    const input = container.querySelector('input')!;
    input.value = 'mine';
    host.tick();
    await nextFrame();

    expect(container.querySelector('input')!.value).toBe('mine');
    container.remove();
  });
});

describe('TextInput end to end (transpiled component, controlled loop)', () => {
  it('typing drives onChanged → app rebuild → retained instance adopts the fresh value', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    new FormHost().mount(container);

    const input = container.querySelector('input')!;
    expect(input).not.toBeNull();

    input.value = 'ana@equantic';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    await nextFrame();

    expect(container.textContent).toContain('echo:ana@equantic');
    expect(container.querySelector('input')!.value).toBe('ana@equantic');

    container.remove();
  });

  it('focus swaps to the 2dp Primary border and blur restores it (internal state)', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    new FormHost().mount(container);

    // Styles are atomic classes now — resolve a live element's effective declarations through
    // the registry seam before matching.
    const liveStyle = (el: Element) =>
      effectiveStyle({
        attributes: {
          class: el.getAttribute('class') ?? undefined,
          style: el.getAttribute('style') ?? undefined,
        },
      });
    const containerDiv = () =>
      [...container.querySelectorAll('div')].find((d) => liveStyle(d).includes('border:'))!;
    const primary = standardTokenValue(photonTheme.colors('primary').base);
    const strong = standardTokenValue(photonTheme.borderStrong);

    expect(liveStyle(containerDiv())).toContain(`border: 1px solid ${strong}`);
    expect(liveStyle(containerDiv())).toContain('padding: 0 14px 0 14px');

    container.querySelector('input')!.focus();
    await nextFrame();
    expect(liveStyle(containerDiv())).toContain(`border: 2px solid ${primary}`);
    expect(liveStyle(containerDiv())).toContain('padding: 0 13px 0 13px');

    container.querySelector('input')!.blur();
    await nextFrame();
    expect(liveStyle(containerDiv())).toContain(`border: 1px solid ${strong}`);

    container.remove();
  });
});

/** Search host: clear must route "" through onChanged (the controlled model). */
class SearchHost extends StatefulComponent {
  query = 'rio';
  submitted = 0;

  build(): Column {
    const column = new Column(8);
    column.add(
      new SearchField(
        this.query,
        (value: string) => this.setState(() => (this.query = value)),
        'Search…',
        () => this.setState(() => this.submitted++),
      ) as never,
    );
    column.add(new Text(`q:${this.query}|s:${this.submitted}`, 'caption'));
    return column as never;
  }
}

describe('SearchField end to end (transpiled component)', () => {
  it('clear routes an empty query through onChanged; Enter fires onSubmit', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    new SearchHost().mount(container);

    expect(container.textContent).toContain('q:rio|s:0');
    expect(container.querySelector('input')!.getAttribute('aria-label')).toBe(
      'Search…',
      // The pill has no visible label — the placeholder text is promoted to the real name.
    );
    const clear = container.querySelector('button')!;
    expect(clear.getAttribute('aria-label')).toBe('Clear search');

    clear.click();
    await nextFrame();
    expect(container.textContent).toContain('q:|s:0');
    expect(container.querySelector('input')!.value).toBe('');
    expect(container.querySelector('button')).toBeNull();

    container
      .querySelector('input')!
      .dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    await nextFrame();
    expect(container.textContent).toContain('|s:1');

    container.remove();
  });
});

describe('a text input hands its formatter to its entry (#1974)', () => {
  /** Every node of a built tree, through each field that holds a node or a list of them. */
  const walk = (node: unknown, found: unknown[] = []): unknown[] => {
    if (node === null || typeof node !== 'object') return found;
    found.push(node);
    for (const value of Object.values(node as Record<string, unknown>)) {
      if (Array.isArray(value)) value.forEach((item) => walk(item, found));
      else if (value !== null && typeof value === 'object' && 'nodeKind' in (value as object)) walk(value, found);
    }
    return found;
  };
  const entryOf = (input: TextInput) =>
    walk(input.build({ theme: photonTheme, typeScale: TypeScale.none } as never)).find((node) => node instanceof TextEntry) as TextEntry;
  const formatter = () => ({
    format: (current: unknown) => current,
    command: () => null,
    prose: false,
    overwriting: false,
    isLiteral: () => false,
  });

  it('on its first build and on a parent\'s second, as the C# TextInputTests do', () => {
    const first = formatter();
    const second = formatter();
    // Through the factory a page calls, which hands the formatter on as the C# one does.
    const field = (formatter: unknown) =>
      UI$textInput('', () => {}, Text.fromString('CPF') as never, null, null, null, null, 'large', null, 'text', null, null, null, null, false, false, false, null, formatter);
    const kept = field(first);
    expect(entryOf(kept).formatter).toBe(first);
    kept.adoptConfig(field(second));
    expect(entryOf(kept).formatter).toBe(second);
  });
});
