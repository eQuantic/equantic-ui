import { beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { GlobalKey } from './components/GlobalKey';
import { Box, BoxStyle, Column, DescriptionPart, Group, LabelPart, MergeSemantics, Pressable, Row, Text, TextEntry } from './vocabulary';
import type { VisualNodeValue } from './nodes';

/**
 * What a part names is listed by the ids of the words a merge hid from the part (#2856), so a component inside the part
 * that draws again draws again with what the part names: alone, it left the list pointing at words that were gone, or
 * without the words it had gained. And one that stands holds the control the part names: what the merge reads is written
 * on the control the page draws, and on no copy of it.
 */

const drawn = () => new Promise<void>((done) => requestAnimationFrame(() => requestAnimationFrame(() => done())));
const text = (content: string) => new Text(content, 'label');
const holding = (into: Row | Column, children: unknown[]) => {
  for (const child of children) into.add(child as never);
  return into as unknown as VisualNodeValue;
};
const row = (...children: unknown[]) => holding(new Row(0), children);
const column = (...children: unknown[]) => holding(new Column(0), children);
const merged = (node: unknown) => new MergeSemantics(node as never);

/** A component whose words change when it is told to, and nothing around it with them. */
class Title extends StatefulComponent {
  private changed = false;
  constructor(private readonly draw: (changed: boolean) => unknown) {
    super();
  }
  change(): void {
    this.setState(() => (this.changed = true));
  }
  build(): VisualNodeValue {
    return this.draw(this.changed) as VisualNodeValue;
  }
}

class Page extends StatefulComponent {
  constructor(private readonly tree: VisualNodeValue) {
    super();
  }
  build(): VisualNodeValue {
    return this.tree;
  }
}

/** What a reader hears an element's `attribute` point at: a hidden element's words when it is pointed at itself. */
function heard(selector: string, attribute: string): string {
  const read = (node: Node, whole: boolean): string =>
    node instanceof Element
      ? [...node.childNodes]
          .filter((inner) => whole || !(inner instanceof Element) || inner.getAttribute('aria-hidden') !== 'true')
          .map((inner) => read(inner, whole))
          .join(' ')
      : (node.textContent ?? '');
  const ids = document.querySelector(selector)!.getAttribute(attribute)!.split(' ');
  return ids
    .map((id) => document.getElementById(id))
    .map((at) => (at ? read(at, at.getAttribute('aria-hidden') === 'true') : '(gone)'))
    .join(' ')
    .replace(/\s+/g, ' ')
    .trim();
}

describe('a component inside a part that draws again', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  const field = (part: unknown) => column(part, new TextEntry('', {} as never));
  const group = (part: unknown) => new Group(column(part, text('Monthly')) as never);

  it.each([
    [
      'gains a word inside its merge',
      (title: Title) => group(new LabelPart(title as never)),
      (changed: boolean) => merged(changed ? row(text('Rename'), text('file')) : row(text('Rename'))),
      '[role=group]',
      'aria-labelledby',
      ['Rename', 'Rename file'],
    ],
    [
      'loses its merge',
      (title: Title) => group(new LabelPart(title as never)),
      (changed: boolean) => row(changed ? text('Rename') : merged(text('Rename'))),
      '[role=group]',
      'aria-labelledby',
      ['Rename', 'Rename'],
    ],
    [
      'gains a merge',
      (title: Title) => field(new LabelPart(title as never)),
      (changed: boolean) => row(changed ? merged(row(text('E-mail'), text('required'))) : text('E-mail')),
      'input',
      'aria-labelledby',
      ['E-mail', 'E-mail required'],
    ],
    [
      'changes a word beside its merge',
      (title: Title) => field(new DescriptionPart(title as never)),
      (changed: boolean) => row(text(changed ? '1 of 10' : '0 of 10'), merged(text('characters'))),
      'input',
      'aria-describedby',
      ['0 of 10 characters', '1 of 10 characters'],
    ],
  ])('names it by its new words when it %s', async (_, around, draw, selector, attribute, [before, after]) => {
    const title = new Title(draw as (changed: boolean) => unknown);
    const host = document.createElement('div');
    document.body.appendChild(host);
    new Page(around(title) as unknown as VisualNodeValue).mount(host);
    expect(heard(selector, attribute)).toBe(before);

    title.change();
    await drawn();

    expect(heard(selector, attribute)).toBe(after);
  });
});

describe('a component that stands where a merge and a part arrive around it', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  const check = () => new Pressable(text('') as never, () => {}, null, true, false, null, 'checkbox');

  /** A component that builds the one node it holds every time, so it stands wherever its key carries it. */
  class Kept extends StatefulComponent {
    readonly globalKey = new GlobalKey('kept');
    private readonly held = row(new Box(new BoxStyle({}), check() as never));
    build(): VisualNodeValue {
      return this.held;
    }
  }

  class Moving extends StatefulComponent {
    private moved = false;
    constructor(private readonly before: unknown, private readonly after: unknown) {
      super();
    }
    move(): void {
      this.setState(() => (this.moved = true));
    }
    build(): VisualNodeValue {
      return (this.moved ? this.after : this.before) as VisualNodeValue;
    }
  }

  const second = (part: (words: unknown) => unknown) => (kept: Kept) =>
    merged(row(new Pressable(text('First') as never, () => {}), column(part(text('Agree')), kept)));

  it.each([
    ['names a second control', second((words) => new LabelPart(words as never)), 'aria-labelledby', 'Agree'],
    ['describes one', second((words) => new DescriptionPart(words as never)), 'aria-describedby', 'Agree'],
    [
      'names its only control',
      (kept: Kept) => merged(column(new LabelPart(text('Agree') as never), kept, text('to the terms'))),
      'aria-labelledby',
      'Agree to the terms',
    ],
  ])('%s by the words the merge hid', async (_, after, attribute, name) => {
    const kept = new Kept();
    const page = new Moving(row(text('Agree'), kept), after(kept));
    const host = document.createElement('div');
    document.body.appendChild(host);
    page.mount(host);

    page.move();
    await drawn();

    expect(heard('[role=checkbox]', attribute)).toBe(name);
    const once = host.innerHTML;
    page.move();
    await drawn();
    expect(host.innerHTML, 'as the next render draws it').toBe(once);
  });
});
