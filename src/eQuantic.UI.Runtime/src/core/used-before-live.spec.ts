/**
 * What a person did with a field of the served page before its code ran counts as done (#2874).
 *
 * The page is drawn by the server and its module takes as long as the network does, so a person types into a field
 * nothing listens to yet. Each case serves a page's own markup, uses it as a browser does, with no event the page could
 * hear, and hydrates another instance over it, as the boot does.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent, StatelessComponent, type UiComponent } from './component';
import { LayoutHost, type LayoutClass } from './layout-host';
import { Column, Pressable, Text, VisualNode } from '../shared/vocabulary';
import type { VisualNodeValue } from '../shared/nodes';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { TextInput } from '../shared/components/TextInput';

setPhotonTheme(photonTheme);

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

function column(...children: unknown[]): VisualNodeValue {
  const node = new Column(0);
  for (const child of children) node.add(child as never);
  return node as unknown as VisualNodeValue;
}

/** What the page heard and when its lifecycle ran, in order. */
let heard: string[] = [];

/** A form of two fields, and a button that renders the page and is no business of either. */
class NamePage extends StatefulComponent {
  name = '';
  city = '';
  count = 0;

  onMount(): void {
    heard.push('mounted');
  }

  build(): VisualNodeValue {
    return column(
      new TextInput(
        this.name,
        (value: string) => this.setState(() => heard.push(`name ${(this.name = value)}`)),
        VisualNode.fromString('Name'),
      ),
      new TextInput(
        this.city,
        (value: string) => this.setState(() => heard.push(`city ${(this.city = value)}`)),
        VisualNode.fromString('City'),
      ),
      new Pressable(
        new Text(`pressed ${this.count}`, 'label'),
        () => this.setState(() => this.count++),
        'Count',
      ),
    );
  }
}

/** The same form, below the root of a page. */
class PageOfAForm extends StatelessComponent {
  build(): VisualNodeValue {
    return column(new NamePage());
  }
}

/** The page's own markup, as the server sent it. */
function served(page: { mount(container: HTMLElement): void }): HTMLElement {
  const drawn = document.createElement('div');
  page.mount(drawn);
  const container = document.body.appendChild(document.createElement('div'));
  container.innerHTML = drawn.innerHTML;
  heard = [];
  return container;
}

const fields = (container: HTMLElement): HTMLInputElement[] => [
  ...container.querySelectorAll('input'),
];

async function press(container: HTMLElement): Promise<void> {
  container.querySelector('button')!.click();
  await nextFrame();
}

describe('what a person typed before the page was live', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    heard = [];
  });

  afterEach(() => vi.restoreAllMocks());

  it('is told to the page once it is mounted, and the next render keeps it', async () => {
    const container = served(new NamePage());
    fields(container)[0].value = 'Ada Lovelace';
    const page = new NamePage();
    page.hydrate(container);

    expect(heard).toEqual(['mounted', 'name Ada Lovelace']);
    await press(container);
    expect(page.count).toBe(1);
    expect(page.name).toBe('Ada Lovelace');
    expect(fields(container).map((field) => field.value)).toEqual(['Ada Lovelace', '']);
    expect(heard).toEqual(['mounted', 'name Ada Lovelace']);
  });

  it.each<[string, () => UiComponent]>([
    ['in a form below the root of the page', () => new PageOfAForm() as unknown as UiComponent],
    ['in a page mounted over the markup', () => new NamePage()],
  ])('is told in the order of the document: %s', async (where, make) => {
    const container = served(make() as never);
    const [name, city] = fields(container);
    city.value = 'London';
    name.value = 'Ada';
    if (where.includes('mounted')) {
      container.dataset.ssr = 'true';
      (make() as unknown as { mount(at: HTMLElement): void }).mount(container);
    } else (make() as unknown as { hydrate(at: HTMLElement): void }).hydrate(container);

    expect(heard).toEqual(['mounted', 'name Ada', 'city London']);
    await press(container);
    expect(fields(container)).toEqual([name, city]);
    expect([name.value, city.value]).toEqual(['Ada', 'London']);
  });

  it('is told to a page the app draws in its layout', async () => {
    class Framed extends StatelessComponent {
      constructor(private readonly body: VisualNodeValue) {
        super();
      }
      build(): VisualNodeValue {
        return column(new Text('The app', 'label'), this.body);
      }
    }
    const layout = Framed as unknown as LayoutClass;
    const container = served(new LayoutHost(layout, new NamePage()));
    fields(container)[1].value = 'London';
    new LayoutHost(layout, new NamePage()).hydrate(container);

    expect(heard).toEqual(['mounted', 'city London']);
    await press(container);
    expect(fields(container)[1].value).toBe('London');
  });

  it('is the last word over what the page writes in the field as it mounts', async () => {
    class Remembering extends NamePage {
      onMount(): void {
        super.onMount();
        this.setState(() => (this.name = 'Grace'));
      }
    }
    const container = served(new NamePage());
    fields(container)[0].value = 'Ada';
    const page = new Remembering();
    page.hydrate(container);
    await nextFrame();

    expect(page.name).toBe('Ada');
    expect(fields(container)[0].value).toBe('Ada');
  });

  it('is nothing where nobody typed', () => {
    const container = served(new NamePage());
    new NamePage().hydrate(container);
    expect(heard).toEqual(['mounted']);
  });
});
