/**
 * A handler reads the fields its own component's `setState` wrote, before anything renders (#2264).
 *
 * Flutter's `setState` runs its callback before it returns and leaves only the build for later, so a second gesture's
 * handler reads the state the first one's wrote. The benchmark's form page was reported to break that: its terms box
 * ticked and its form submitted in one burst sent the terms as they were. Here the page is that one, over the
 * library's own components, and every gesture of a case runs in ONE task, which is what keeps a render from coming
 * between the gesture that writes and the handler that reads. The frame is stubbed for a runtime that renders on it.
 * A `setState` that left its callback for later sends the old value in every case.
 *
 * A value a PARENT hands a component is another matter: it is the one of the parent's last build, as Flutter's
 * `widget.value` is, so a control that adds to the value it was handed counts once for two gestures of one task.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent, StatelessComponent } from './component';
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

  send(): void {
    sent.push(`${this.name}|${this.terms}`);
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
      new Button(VisualNode.fromString('Submit'), 'primary', 'medium', () =>
        this.send(),
      ) as unknown as Text,
    );
    return column;
  }
}

/** A page that holds the form below its root. */
class PageOfAForm extends StatelessComponent {
  build(): Column {
    const column = new Column(12);
    column.add(new FormPage() as unknown as Text);
    return column;
  }
}

function mounted(page: FormPage | PageOfAForm = new FormPage()): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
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
    expect(terms(container).getAttribute('aria-checked')).toBe('false'); // Nothing has rendered yet.
    submit(container).click();

    expect(sent).toEqual(['|true']);
  });

  it('a submit reads the box ticked in a form below the page', () => {
    const container = mounted(new PageOfAForm());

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
