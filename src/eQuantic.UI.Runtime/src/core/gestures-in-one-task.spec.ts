/**
 * A handler reads what the gesture before it wrote, painted or not (#2264).
 *
 * Flutter's `setState` runs its callback before it returns and leaves only the build to the frame, so a second
 * gesture's handler reads the state the first one's wrote. The benchmark's form page was reported to break that: its
 * terms box ticked and its form submitted in one burst sent the terms as they were. Here the page is that one, over
 * the library's own components. Every gesture of a case runs in ONE task and no frame comes, so nothing renders
 * between the gesture that writes and the handler that reads. A `setState` that left its callback for later sends the
 * old value in both cases.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from './component';
import { Column, Text, VisualNode } from '../shared/vocabulary';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { Button } from '../shared/components/Button';
import { Checkbox } from '../shared/components/Checkbox';
import { TextInput } from '../shared/components/TextInput';

setPhotonTheme(photonTheme);

/** What each submit read, in order. */
let sent: string[] = [];

/** The form page of the benchmark, a field, a box and a button: each handler reads the page's fields. */
class FormPage extends StatefulComponent {
  name = '';
  terms = false;

  async send(): Promise<void> {
    sent.push(`${this.name}|${this.terms}`);
    await Promise.resolve();
    this.setState(() => {});
  }

  build(): Column {
    const column = new Column(12);
    column.add(
      new TextInput(
        this.name,
        (value: string) => this.setState(() => (this.name = value)),
        VisualNode.fromString('Name'),
      ) as unknown as Text,
    );
    column.add(
      new Checkbox(
        this.terms,
        () => this.setState(() => (this.terms = !this.terms)),
        VisualNode.fromString('Terms'),
      ) as unknown as Text,
    );
    column.add(
      new Button(
        VisualNode.fromString('Submit'),
        'primary',
        'medium',
        () => void this.send(),
      ) as unknown as Text,
    );
    return column;
  }
}

function mounted(): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  new FormPage().mount(container);
  return container;
}

const terms = (container: HTMLElement) =>
  container.querySelector('[role="checkbox"]') as HTMLElement;
const submit = (container: HTMLElement) =>
  Array.from(container.querySelectorAll('button')).find((button) =>
    button.textContent?.includes('Submit'),
  ) as HTMLElement;

function type(container: HTMLElement, value: string): void {
  const input = container.querySelector('input') as HTMLInputElement;
  input.value = value;
  input.dispatchEvent(new Event('input', { bubbles: true }));
}

describe('the gestures of one task', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    sent = [];
    vi.stubGlobal('requestAnimationFrame', () => 0);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('a submit reads the box ticked in the same task', () => {
    const container = mounted();

    terms(container).click();
    submit(container).click();

    expect(sent).toEqual(['|true']);
  });

  it('a submit reads the text typed and the box ticked twice in the same task', () => {
    const container = mounted();

    type(container, 'Ana');
    terms(container).click();
    submit(container).click();
    terms(container).click();
    submit(container).click();

    expect(sent).toEqual(['Ana|true', 'Ana|false']);
  });
});
