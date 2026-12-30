/**
 * The form model's transpiled twin — the same C# the server validates with, running in the
 * browser. These expectations are CROSS-PINNED with FormModelTests.cs: the literals below appear
 * there too, asserted against the .NET compilation.
 *
 * Two of them exist because of what the transpiler got wrong the first time this model crossed:
 * `double.TryParse` with a culture overload emitted the number STYLE where the out variable
 * belonged, and a `Func<string, bool>` parameter reached TypeScript spelled in C#. Both are fixed
 * in the emitter, and these run the emitted code to keep them fixed.
 */

import { afterEach, describe, expect, it, vi } from 'vitest';
import { getServerActionsClient } from '../core/server-actions';
import { CancellationTokenSource, delay, type CancellationToken } from '../utils/cancellation';
import { FieldError } from './components/FieldError';
import { FormController } from './components/FormController';
import { Rules$custom } from './components/Rules$custom';
import { Rules$email } from './components/Rules$email';
import { Rules$matches } from './components/Rules$matches';
import { Rules$minLength } from './components/Rules$minLength';
import { Rules$range } from './components/Rules$range';
import { Rules$required } from './components/Rules$required';
import { Rules$when } from './components/Rules$when';
import { ServerValidationException } from './components/ServerValidationException';

afterEach(() => vi.unstubAllGlobals());

/** A server that never answers: the request ends when the page gives it up. */
const unanswered = (_: unknown, { signal }: { signal: AbortSignal }) =>
  new Promise((_answer, refuse) =>
    signal.addEventListener('abort', () => refuse(new DOMException('Aborted', 'AbortError'))),
  );

const filled = () => {
  const form = signUp();
  form.set('email', 'ana@equantic.tech');
  form.set('password', 'correcthorse');
  form.set('confirm', 'correcthorse');
  return form;
};

const signUp = () => {
  const form = new FormController();
  form.add('email', '', [Rules$required(), Rules$email()]);
  const password = form.add('password', '', [Rules$required(), Rules$minLength(8)]);
  form.add('confirm', '', [Rules$required(), Rules$matches(password)]);
  return form;
};

describe('the form model in the browser (C# cross-pin)', () => {
  it('computes an error immediately and shows it only once the field is left', () => {
    const form = signUp();
    const email = form.field('email')!;

    expect(email.error).not.toBeNull();
    expect(email.visibleError).toBeNull();

    email.touch();
    expect(email.visibleError).toBe('This field is required.');
  });

  it('follows every keystroke once touched', () => {
    const form = signUp();
    form.touch('email');

    form.set('email', 'ana@');
    expect(form.field('email')!.visibleError).toBe('Enter a valid email address.');

    form.set('email', 'ana@equantic.tech');
    expect(form.field('email')!.visibleError).toBeNull();
  });

  it('separates touched from dirty', () => {
    const form = new FormController();
    const name = form.add('name', 'Ana');

    name.touch();
    expect(name.touched).toBe(true);
    expect(name.dirty).toBe(false);

    name.set('Ana Beatriz');
    expect(form.dirty).toBe(true);
  });

  /** The rule whose emission was broken: a numeric range parsed through the culture overload. */
  it('reads a numeric range (the TryParse the emitter used to mangle)', () => {
    const form = new FormController();
    const age = form.add('age', '', [Rules$range(18, 120)]);

    age.set('42');
    expect(age.error).toBeNull();

    age.set('7');
    expect(age.error).toBe('Enter a number between 18 and 120.');

    age.set('not a number');
    expect(age.error).toBe('Enter a number between 18 and 120.');

    age.set('');
    expect(age.error).toBeNull();
  });

  /**
   * The range rule reads the value as `double.TryParse` reads it under `NumberStyles.Any` (#376):
   * a number with a unit after it is not a number. Through `parseFloat`, "42kg" was 42 and passed.
   * Cross-pinned with FormModelTests.TheRangeRuleReadsANumberAsDotNetDoes.
   */
  it.each([
    ['42', true],
    ['7', false],
    ['not a number', false],
    ['42kg', false],
    ['4.2e1', true],
    ['(42)', false],
    ['', true],
  ])('reads %j as a number the way .NET does, valid: %s', (value, valid) => {
    const form = new FormController();
    const age = form.add('age', '', [Rules$range(18, 120)]);

    age.set(value);

    expect(age.error === null).toBe(valid);
  });

  /** The signature whose annotation was broken: a rule built from a bare predicate. */
  it('takes a custom predicate (the Func<string, bool> the emitter used to spell in C#)', () => {
    const form = new FormController();
    const coupon = form.add('coupon', '', [
      Rules$custom('Coupons start with EQ.', (value: string) => value.startsWith('EQ')),
    ]);

    coupon.set('EQ-2026');
    expect(coupon.error).toBeNull();

    coupon.set('SALE');
    expect(coupon.error).toBe('Coupons start with EQ.');
  });

  it('judges a cross-field rule against the value as it is NOW', () => {
    const form = signUp();
    form.set('password', 'correcthorse');
    form.set('confirm', 'correcthorse');
    expect(form.field('confirm')!.error).toBeNull();

    form.set('password', 'correcthorsebattery');
    expect(form.field('confirm')!.error).toBe('The two values do not match.');
  });

  it('reveals every error instead of doing nothing when an invalid form is submitted', async () => {
    const form = signUp();
    form.set('email', 'ana@equantic.tech');
    let ran = false;

    const ok = await form.submitAsync(async () => {
      ran = true;
    });

    expect(ok).toBe(false);
    expect(ran).toBe(false);
    expect(form.field('password')!.visibleError).toBe('This field is required.');
  });

  it('refuses a second submit while the first is in flight', async () => {
    const form = signUp();
    form.set('email', 'ana@equantic.tech');
    form.set('password', 'correcthorse');
    form.set('confirm', 'correcthorse');

    let release!: () => void;
    const gate = new Promise<void>((resolve) => (release = resolve));
    let runs = 0;

    const first = form.submitAsync(async () => {
      runs++;
      await gate;
    });
    const second = await form.submitAsync(async () => {
      runs++;
    });

    expect(second).toBe(false);
    expect(form.submitting).toBe(true);

    release();
    expect(await first).toBe(true);
    expect(runs).toBe(1);
    expect(form.submitting).toBe(false);
  });

  it('turns a throwing submit into form state', async () => {
    const form = signUp();
    form.set('email', 'ana@equantic.tech');
    form.set('password', 'correcthorse');
    form.set('confirm', 'correcthorse');

    const ok = await form.submitAsync(async () => {
      throw new Error('Service unavailable');
    });

    expect(ok).toBe(false);
    expect(form.submitError).toBe('Service unavailable');
    expect(form.submitting).toBe(false);
  });

  // Cross-pinned with FormModelTests.cs (#3025): a Server Action, whose request the token ends, and a wait of the page's own.
  it.each<[string, (token: CancellationToken) => Promise<unknown>]>([
    [
      'a Server Action',
      (token) => getServerActionsClient().invoke('App.Page/Save', [], { cancellationTokens: [token] }),
    ],
    ['a wait', (token) => delay(60_000, token)],
  ])('says nothing of a submit that was cancelled: %s', async (_, work) => {
    vi.stubGlobal('fetch', unanswered);
    const form = filled();
    const changed = vi.fn();
    form.changed = changed;
    const stop = new CancellationTokenSource();

    const submit = form.submitAsync(() => work(stop.token));
    expect(form.submitting).toBe(true);
    stop.cancel();

    expect(await submit).toBe(false);
    expect(form.submitError).toBeNull();
    expect(form.submitting).toBe(false);
    expect(changed).toHaveBeenCalledTimes(3);
  });

  it('says that the wait for a Server Action ran out', async () => {
    vi.stubGlobal('fetch', unanswered);
    const form = filled();

    const ok = await form.submitAsync(() =>
      getServerActionsClient().invoke('App.Page/Save', [], { timeoutMs: 5 }),
    );

    expect(ok).toBe(false);
    expect(form.submitError).toContain('timed out');
  });

  it("puts a server's refusal on the fields it names, and what names no field on the form", async () => {
    const form = signUp();
    form.set('email', 'ana@equantic.tech');
    form.set('password', 'correcthorse');
    form.set('confirm', 'correcthorse');

    const ok = await form.submitAsync(async () => {
      throw new ServerValidationException('One or more validation errors occurred.', [
        new FieldError('email', 'That address is already registered.'),
        new FieldError('', 'The plan is full.'),
      ]);
    });

    expect(ok).toBe(false);
    expect(form.field('email')?.visibleError).toBe('That address is already registered.');
    expect(form.submitError).toBe('The plan is full.');
    expect(form.submitting).toBe(false);
  });

  it('puts the message of a refusal that carries no error on the form', async () => {
    const form = signUp();
    form.set('email', 'ana@equantic.tech');
    form.set('password', 'correcthorse');
    form.set('confirm', 'correcthorse');

    const ok = await form.submitAsync(async () => {
      throw new ServerValidationException('The registrations are closed.', []);
    });

    expect(ok).toBe(false);
    expect(form.submitError).toBe('The registrations are closed.');
  });

  it('puts a server error naming no field on the form when the page applies the verdict itself', () => {
    const form = signUp();

    form.applyServerErrors([new FieldError('Address.PostalCode', 'Too short.')]);
    expect(form.submitError).toBe('Too short.');

    form.applyServerErrors([new FieldError('Address.PostalCode', 'Too short.')], 'Check the address.');
    expect(form.submitError).toBe('Check the address. Too short.');
  });

  /**
   * Conditional validation, cross-pinned with FormModelTests.cs. A rule that only applies under a
   * condition, and a field that is not being asked at all — the two halves of a form whose shape
   * changes as it is filled in.
   */
  it('does not ask a conditional rule while its condition is false', () => {
    const form = new FormController();
    const kind = form.add('kind', 'personal');
    form.add('taxNumber', '', [Rules$when(() => kind.value === 'company', Rules$required())]);

    expect(form.valid).toBe(true);

    form.set('kind', 'company');

    expect(form.valid).toBe(false);
    expect(form.field('taxNumber')?.error).toBe('This field is required.');
  });

  it('an irrelevant field holds no error, blocks nothing, and keeps what was typed', () => {
    const form = new FormController();
    const contact = form.add('contact', 'phone');
    form.add('phone', '', [Rules$required(), Rules$minLength(9)], () => contact.value === 'phone');

    form.set('phone', '123');
    form.touch('phone');
    expect(form.field('phone')?.visibleError).toBe('Use at least 9 characters.');

    form.set('contact', 'email');

    expect(form.field('phone')?.relevant).toBe(false);
    expect(form.field('phone')?.visibleError).toBe(null);
    expect(form.valid).toBe(true);
    expect(form.field('phone')?.value).toBe('123');
  });
});
