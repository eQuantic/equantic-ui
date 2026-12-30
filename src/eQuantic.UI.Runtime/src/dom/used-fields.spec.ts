/**
 * What each kind of field says of what a person did with it before the page was live (#2874): the events the browser sent when
 * nothing listened, and none for a field nobody used, whatever the browser itself shows in it.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { EventHandler, HtmlNode } from '../core/types';
import { UNMEASURED_MARK, type HydrationResult } from './reconciler';
import { RenderManager } from './renderer';
import { sayWhatWasUsed } from './used-fields';

let heard: string[] = [];

/** The client's tree over `element`, with a handler of its own on each field. */
function treeOf(element: Element): HtmlNode {
  const says = (event: string): EventHandler =>
    ((value: unknown) =>
      heard.push(`${element.id} ${event} ${String(value)}`)) as unknown as EventHandler;
  return {
    tag: element.tagName.toLowerCase(),
    attributes: Object.fromEntries([...element.attributes].map(({ name, value }) => [name, value])),
    events: /^(input|textarea|select)$/i.test(element.tagName)
      ? { input: says('input'), change: says('change') }
      : {},
    children: [...element.childNodes].map((child) =>
      child instanceof Element
        ? treeOf(child)
        : {
            tag: '#text',
            attributes: {},
            events: {},
            children: [],
            textContent: child.textContent ?? '',
          },
    ),
  };
}

const field = <T extends Element>(id: string): T => document.getElementById(id) as unknown as T;

/** Serves `markup`, lets a person use it, and hydrates it with the client's tree, which is `client` where it is another. */
function live(markup: string, use: () => void = () => {}, client = markup): HydrationResult {
  document.body.innerHTML = `<div><form>${client}</form></div>`;
  const tree = treeOf(document.body.querySelector('form')!);
  document.body.innerHTML = `<div><form>${markup}</form></div>`;
  const container = document.body.firstElementChild as HTMLElement;
  use();
  const result = new RenderManager().hydrate(tree, container);
  expect(heard).toEqual([]);
  return sayWhatWasUsed(result);
}

describe('a field used before the page was live', () => {
  beforeEach(() => (heard = []));
  afterEach(() => {
    vi.restoreAllMocks();
    document.body.innerHTML = '';
  });

  it('says it changed as the focus leaves it, and only that it was typed in while it has it', () => {
    live('<input id="name"><textarea id="note">Dear</textarea>', () => {
      field<HTMLInputElement>('name').value = 'Ada';
      field<HTMLTextAreaElement>('note').value = 'Dear Ana';
      field<HTMLTextAreaElement>('note').focus();
    });
    expect(heard).toEqual(['name input Ada', 'name change Ada', 'note input Dear Ana']);
  });

  it.each<[string, string, string[]]>([
    ['number', '12', ['input 12']],
    ['search', 'cake', ['input cake']],
    ['range', '80', ['input 80', 'change 80']],
    ['date', '2026-12-31', ['input 2026-12-31', 'change 2026-12-31']],
    ['color', '#ff0000', ['input #ff0000', 'change #ff0000']],
  ])('that has the focus says what a browser said by then: %s', (type, value, said) => {
    live(`<input id="it" type="${type}">`, () => {
      field<HTMLInputElement>('it').value = value;
      field<HTMLInputElement>('it').focus();
    });
    expect(heard).toEqual(said.map((words) => `it ${words}`));
  });

  it('says a box that was ticked and one that was cleared', () => {
    live('<input id="news" type="checkbox"><input id="terms" type="checkbox" checked>', () => {
      field<HTMLInputElement>('news').checked = true;
      field<HTMLInputElement>('news').focus();
      field<HTMLInputElement>('terms').checked = false;
    });
    expect(heard).toEqual([
      'news input true',
      'news change true',
      'terms input false',
      'terms change false',
    ]);
  });

  it('says the radio that was picked, and nothing of the one that no longer is', () => {
    live(
      '<input id="card" type="radio" name="by" value="card" checked>' +
        '<input id="cash" type="radio" name="by" value="cash">',
      () => (field<HTMLInputElement>('cash').checked = true),
    );
    expect(heard).toEqual(['cash input cash', 'cash change cash']);
  });

  it('says what was picked in a list', () => {
    const options =
      '<option value="pt">Portugal</option><option value="br">Brazil</option><option value="fr">France</option>';
    live(`<select id="first">${options}</select><select id="other">${options}</select>`, () => {
      field<HTMLSelectElement>('other').value = 'br';
    });
    expect(heard).toEqual(['other input br', 'other change br']);
    expect(field<HTMLSelectElement>('other').value).toBe('br');
  });

  /** A browser stands a range with no value at its middle, and a colour at black, where happy-dom leaves both empty
   * (`tests/e2e/tests/fields-before-live.spec.ts` asks the browsers). */
  function asABrowserShows(): void {
    const { get } = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')!;
    const shown: Record<string, string> = { range: '5', color: '#000000' };
    vi.spyOn(HTMLInputElement.prototype, 'value', 'get').mockImplementation(function (
      this: HTMLInputElement,
    ) {
      return (get!.call(this) as string) || (shown[this.type] ?? '');
    });
  }

  it('is not one whose value the browser writes by itself', () => {
    asABrowserShows();
    live(
      '<input id="level" type="range" min="0" max="10"><input id="ink" type="color">' +
        '<select id="empty"></select><input id="kept" value="as served">',
    );
    expect(heard).toEqual([]);
  });

  it('is a range that was moved', () => {
    asABrowserShows();
    live('<input id="level" type="range" min="0" max="10">', () => {
      field<HTMLInputElement>('level').value = '8';
    });
    expect(heard).toEqual(['level input 8', 'level change 8']);
  });
});

/** The server draws a part on widths it could not measure, or another tree than the client's, and the client draws its own. */
describe('a field used in a part the client draws again', () => {
  beforeEach(() => {
    heard = [];
    vi.spyOn(console, 'warn').mockImplementation(() => {});
  });
  afterEach(() => {
    document.body.innerHTML = '';
    vi.restoreAllMocks();
  });

  /** Types in the field and stands in the middle of the word. */
  function typeIn(id: string, words: string): void {
    const typed = field<HTMLInputElement>(id);
    typed.value = words;
    typed.focus();
    typed.setSelectionRange(1, 3, 'backward');
  }

  it.each<[string, string, string, boolean]>([
    [
      'where the server could not measure',
      `<div ${UNMEASURED_MARK}><p>Name</p><input id="name"></div><input id="city">`,
      '<div><p>Name</p><input id="name"></div><input id="city">',
      true,
    ],
    [
      'where the whole page is drawn again',
      '<p>Name</p><input id="name"><input id="city">',
      '<h2>Name</h2><p>Your own</p><input id="city"><input id="name">',
      false,
    ],
  ])('is handed what was typed, with the caret: %s', (_, markup, client, adopted) => {
    let served: Element | null = null;
    const result = live(
      markup,
      () => {
        typeIn('name', 'Ada');
        served = field('name');
      },
      client,
    );

    expect(result.success).toBe(adopted);
    const drawn = field<HTMLInputElement>('name');
    expect(drawn).not.toBe(served);
    expect([drawn.value, field<HTMLInputElement>('city').value]).toEqual(['Ada', '']);
    expect(document.activeElement).toBe(drawn);
    expect([drawn.selectionStart, drawn.selectionEnd, drawn.selectionDirection]).toEqual([
      1,
      3,
      'backward',
    ]);
    expect(heard).toEqual(['name input Ada']);
  });

  it('is handed the tick, the pick and the lines', () => {
    const fields =
      '<input id="terms" type="checkbox"><input id="card" type="radio" name="by" checked>' +
      '<input id="cash" type="radio" name="by"><textarea id="note"></textarea>' +
      '<select id="country"><option value="pt">Portugal</option><option value="br">Brazil</option></select>';
    live(
      `<div ${UNMEASURED_MARK}>${fields}</div>`,
      () => {
        field<HTMLInputElement>('terms').checked = true;
        field<HTMLInputElement>('cash').checked = true;
        field<HTMLTextAreaElement>('note').value = 'Ring twice';
        field<HTMLSelectElement>('country').value = 'br';
      },
      `<div>${fields}</div>`,
    );

    expect(field<HTMLInputElement>('terms').checked).toBe(true);
    expect(field('terms').hasAttribute('value')).toBe(false);
    expect(field<HTMLInputElement>('cash').checked).toBe(true);
    expect(field<HTMLInputElement>('card').checked).toBe(false);
    expect(heard.filter((said) => said.includes('input'))).toEqual([
      'terms input true',
      'cash input on',
      'note input Ring twice',
      'country input br',
    ]);
  });

  it('says what the fields took in the order they stand, whatever they are called', () => {
    const line = (at: number) => `<input id="quantity" class="${at}"><input id="note-${at}">`;
    live(
      `<div ${UNMEASURED_MARK}>${line(1)}${line(2)}</div>`,
      () =>
        [...document.querySelectorAll('input')].forEach((input, at) => (input.value = String(at))),
      `<div>${line(1)}${line(2)}</div>`,
    );
    expect(heard.filter((said) => said.includes('input'))).toEqual([
      'quantity input 0',
      'note-1 input 1',
      'quantity input 2',
      'note-2 input 3',
    ]);
  });

  it('is known by the words that label it', () => {
    const labelled = (by: string) => `<input id="" aria-labelledby="${by}">`;
    live(
      `<div ${UNMEASURED_MARK}>${labelled('name')}${labelled('city')}</div>`,
      () => (document.querySelectorAll('input')[0].value = 'Ada'),
      `<div>${labelled('city')}${labelled('name')}</div>`,
    );
    expect(document.querySelector<HTMLInputElement>('[aria-labelledby="name"]')!.value).toBe('Ada');
    expect(document.querySelector<HTMLInputElement>('[aria-labelledby="city"]')!.value).toBe('');
  });

  it('is not one of several lines nobody touched, whose line breaks the browser writes as one character', () => {
    // As a browser reads the lines, where happy-dom answers them as they were written.
    const { get } = Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value')!;
    vi.spyOn(HTMLTextAreaElement.prototype, 'value', 'get').mockImplementation(function (
      this: HTMLTextAreaElement,
    ) {
      return (get!.call(this) as string).replace(/\r\n?/g, '\n');
    });
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    const lines = '<textarea id="note">Ring&#13;\ntwice</textarea>';
    const result = live(lines.replace('&#13;', ''), () => {}, `${lines}<p>And more</p>`);

    expect(result.success).toBe(false);
    expect(field<HTMLTextAreaElement>('note').defaultValue).toBe('Ring\r\ntwice');
    expect(heard).toEqual([]);
  });

  it('is a box or a radio of its value, wherever the group has it', () => {
    const group = (...values: string[]) =>
      values
        .map(
          (value) =>
            `<input type="radio" name="size" value="${value}"><input type="checkbox" name="with" value="${value}">`,
        )
        .join('');
    const ticked = () =>
      [...document.querySelectorAll('input')]
        .filter((input) => input.checked)
        .map((input) => `${input.type} ${input.value}`);
    live(
      `<div ${UNMEASURED_MARK}>${group('s', 'm', 'l')}</div>`,
      () =>
        [...document.querySelectorAll('input')]
          .slice(0, 2)
          .forEach((input) => (input.checked = true)),
      `<div>${group('l', 'm', 's')}</div>`,
    );
    expect(ticked()).toEqual(['radio s', 'checkbox s']);
    expect([...document.querySelectorAll('input')].map((input) => input.value).join('')).toBe(
      'llmmss',
    );
  });

  it.each<[string, string[], string[], string[]]>([
    ['the option of its value, wherever the list has it', ['br'], ['fr', 'pt', 'br'], ['br']],
    ['each of several', ['pt', 'fr'], ['fr', 'br', 'pt'], ['fr', 'pt']],
    ['nothing where the list lacks one that was picked', ['pt', 'fr'], ['br', 'pt'], []],
  ])('picks %s', (_, picks, client, expected) => {
    const list = (...values: string[]) =>
      `<select id="country" multiple>${values.map((value) => `<option value="${value}">${value}</option>`).join('')}</select>`;
    live(
      `<div ${UNMEASURED_MARK}>${list('pt', 'br', 'fr')}</div>`,
      () => {
        for (const option of field<HTMLSelectElement>('country').options)
          option.selected = picks.includes(option.value);
      },
      `<div>${list(...client)}</div>`,
    );
    expect(
      [...field<HTMLSelectElement>('country').selectedOptions].map((option) => option.value),
    ).toEqual(expected);
    expect(heard).toHaveLength(expected.length > 0 ? 2 : 0);
  });

  it('picks the one of two options of a value that stands where the person picked it', () => {
    const list =
      '<select id="country"><option value="">None</option><option value="pt">Portugal</option><option value="">Other</option></select>';
    live(
      `<div ${UNMEASURED_MARK}>${list}<select id="other">${'<option value="">None</option><option value="">Other</option>'}</select></div>`,
      () => {
        field<HTMLSelectElement>('country').selectedIndex = 1;
        field<HTMLSelectElement>('other').selectedIndex = 1;
      },
      `<div>${list}<select id="other">${'<option value="">None</option><option value="">Other</option>'}</select></div>`,
    );
    expect(field<HTMLSelectElement>('country').selectedIndex).toBe(1);
    expect(field<HTMLSelectElement>('other').selectedIndex).toBe(1);
  });

  it('takes nothing that may have been written in another', () => {
    const quantity = '<input aria-label="Quantity">';
    live(
      `<div ${UNMEASURED_MARK}>${quantity}${quantity}</div>`,
      () => (document.querySelectorAll('input')[1].value = '12'),
      `<div>${quantity}${quantity}${quantity}</div>`,
    );

    expect([...document.querySelectorAll('input')].map((input) => input.value)).toEqual([
      '',
      '',
      '',
    ]);
    expect(heard).toEqual([]);
  });
});
