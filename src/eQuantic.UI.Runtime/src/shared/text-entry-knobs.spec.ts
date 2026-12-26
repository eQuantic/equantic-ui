import { describe, expect, it } from 'vitest';
import { UI$textEntry } from './components/UI$textEntry';
import { TextEntry } from './vocabulary';

/**
 * A text field takes every knob as an argument (#2142): the vocabulary's TextEntry takes them in the order of the C#
 * constructor, and the transpiled factory hands each one over, so a page built on the server and hydrated in the
 * browser holds the same field.
 */
describe('a text entry takes every knob as an argument', () => {
  const changed = (): void => {};
  const submit = (): void => {};
  const focus = (): void => {};
  const formatter = { format: (current: never) => current, command: () => null } as never;

  it("the vocabulary's TextEntry holds every knob it is given, in the C# constructor's order", () => {
    const entry = new TextEntry(
      'v',
      changed,
      'Name',
      'Type',
      true,
      true,
      'Required',
      true,
      submit,
      focus,
      'email',
      formatter,
      'bodyM',
      true,
      true,
      3,
    );
    expect(entry).toMatchObject({
      value: 'v',
      label: 'Name',
      placeholder: 'Type',
      disabled: true,
      obscure: true,
      description: 'Required',
      invalid: true,
      kind: 'email',
      role: 'bodyM',
      autofocus: true,
      selectOnFocus: true,
      lines: 3,
    });
    expect(entry.onChanged).toBe(changed);
    expect(entry.onSubmit).toBe(submit);
    expect(entry.onFocusChanged).toBe(focus);
    expect(entry.formatter).toBe(formatter);
  });

  it('a TextEntry given no knob holds the defaults it had', () => {
    expect(new TextEntry('v')).toMatchObject({
      onChanged: null,
      label: null,
      placeholder: null,
      disabled: false,
      obscure: false,
      description: null,
      invalid: false,
      onSubmit: null,
      onFocusChanged: null,
      kind: 'text',
      formatter: null,
      role: null,
      autofocus: false,
      selectOnFocus: false,
      lines: 1,
      drawsPlaceholder: true,
      readOnly: false,
    });
  });

  it('the transpiled factory hands the entry every knob', () => {
    const entry = UI$textEntry(
      'v',
      changed,
      'Name',
      'Type',
      true,
      true,
      'Required',
      true,
      submit,
      focus,
      'email',
      formatter,
      'bodyM',
      true,
      true,
      3,
    );
    expect(entry).toMatchObject({ label: 'Name', placeholder: 'Type', description: 'Required', kind: 'email', lines: 3 });
    expect(entry.selectOnFocus).toBe(true);
    expect(entry.onSubmit).toBe(submit);
    expect(entry.formatter).toBe(formatter);
  });

  it('a node key still reaches the entry through its config', () => {
    const entry = new TextEntry(
      'v',
      null,
      null,
      null,
      false,
      false,
      null,
      false,
      null,
      null,
      'text',
      null,
      'bodyL',
      false,
      false,
      1,
      true,
      false,
      { key: 'search' },
    );
    expect(entry.key).toBe('search');
  });
});
