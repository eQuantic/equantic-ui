/**
 * Whose press a click is (#2747): the innermost control's under it. The clicks are sent on what a pointer lands on and
 * bubble as the browser's do; that a browser sends the click of a disabled control to the link around it, follows a link by
 * itself and puts the caret in a field is `tests/e2e/tests/press-inside-a-press.spec.ts`'s to show.
 */
import { afterEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { DynamicElement } from '../core/dynamic-element';
import { ListItem } from '../shared/components/ListItem';
import { Tooltip } from '../shared/components/Tooltip';
import { Switch } from '../shared/components/Switch';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { Anchored, Box, BoxStyle, Drawing, Link, Pressable, Row, Text, TextEntry, TextRun, VectorDrawing, VectorPaint, VectorShape } from '../shared/vocabulary';
import { EdgeInsets } from '../shared/value-types';
import { resetPressKeys } from './press-keys';

setPhotonTheme(photonTheme);

let host: HTMLElement;
let heard: string[];

function mount(tree: unknown): void {
  class Page extends StatefulComponent {
    build() {
      return tree as never;
    }
  }
  host = document.createElement('div');
  heard = [];
  document.body.appendChild(host);
  new Page().mount(host);
}

/** What stands beside other content, so nothing around it lends itself to it. */
const beside = (control: unknown) => new Row(8).with(new Text('Report.pdf')).with(control as never);
const button = (name: string, rest: object = {}) => new Pressable(new Text(name), () => heard.push(name), { label: name, ...rest } as never);
const silent = (name: string) => new Pressable(new Text(name), null as never, { label: name } as never);

/** The innermost element that says these words, which a pointer lands on. */
function words(text: string): HTMLElement {
  const all = Array.from(host.querySelectorAll<HTMLElement>('*'));
  return all.filter((element) => element.textContent === text).pop()!;
}

/** A click there, and whether the browser still does what it does by default, which on a link is to follow it. */
function click(on: Element): boolean {
  return on.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, detail: 1 }));
}

afterEach(() => {
  host.remove();
  resetPressKeys();
});

describe('a press inside a press', () => {
  it('is the control\'s that stands beside other content, and the row\'s everywhere else', () => {
    mount(new Pressable(beside(button('Pin')), () => heard.push('row')));

    click(words('Pin'));
    expect(heard).toEqual(['Pin']);
    click(words('Report.pdf'));
    expect(heard).toEqual(['Pin', 'row']);
  });

  it('is the switch\'s at the end of a list\'s row, as the design draws them apart', () => {
    const alerts = new Switch(true, () => heard.push('switch'));
    mount(new ListItem(new Text('Alerts'), null, () => heard.push('row'), null, { trailing: alerts }));

    click(host.querySelector('[role="switch"]')!);
    expect(heard).toEqual(['switch']);
    click(words('Alerts'));
    expect(heard).toEqual(['switch', 'row']);
  });

  it('is the row\'s where the control has nothing to run', () => {
    mount(new Pressable(beside(silent('Pin')), () => heard.push('row')));

    click(words('Pin'));
    expect(heard).toEqual(['row']);
  });

  it('is both\'s where the pressable\'s content is the one control, from the control out, and nobody else\'s', () => {
    const twice = new Pressable(new Pressable(button('Pin'), () => heard.push('between')), () => heard.push('outer'));
    mount(new Pressable(beside(twice), () => heard.push('row')));

    click(words('Pin'));
    expect(heard).toEqual(['Pin', 'between', 'outer']);
  });

  it('is the innermost control\'s alone where the pressable lent itself to one that holds another', () => {
    const holder = new Pressable(beside(button('Pin')), () => heard.push('holder'), { label: 'Holder' } as never);
    mount(new Pressable(new Box(new BoxStyle({}), holder), () => heard.push('outer')));

    click(words('Pin'));
    expect(heard).toEqual(['Pin']);
    click(words('Report.pdf'));
    expect(heard).toEqual(['Pin', 'holder', 'outer']);
  });

  it('is the link\'s that stands in a row, which the browser then follows', () => {
    mount(new Pressable(beside(new Link('/help', new Text('Help'))), () => heard.push('row')));

    expect(click(words('Help'))).toBe(true);
    expect(heard).toEqual([]);
  });

  it('is both\'s where the pressable\'s content is the one link, through the boxes and the pressables that hold only it', () => {
    const closing = new Pressable(new Box(new BoxStyle({}), new Link('/help', new Text('Help'))), () => heard.push('close'));
    const twice = new Pressable(closing, () => heard.push('outer'));
    mount(new Pressable(beside(twice), () => heard.push('row')));

    expect(click(words('Help')), 'the link is followed').toBe(true);
    expect(heard).toEqual(['close', 'outer']);
  });

  it('is every pressable\'s whose content is the one link, one in a row of another too', () => {
    const entry = new Pressable(new Link('/help', new Text('Help')), () => heard.push('track'));
    mount(new Pressable(new Tooltip(entry as never, new Text('The guide')) as never, () => heard.push('close')));

    expect(click(words('Help'))).toBe(true);

    expect(heard).toEqual(['track', 'close']);
  });

  it('is the control\'s alone that a component in the row draws after the row was drawn', async () => {
    let fail = () => {};
    class Status extends StatefulComponent {
      private failed = false;
      build() {
        fail = () => this.setState(() => (this.failed = true));
        return (this.failed ? button('Retry') : new Text('Loading')) as never;
      }
    }
    mount(new Pressable(new Row(8).with(new Text('Upload')).with(new Status() as never), () => heard.push('row')));
    fail();
    await Promise.resolve();

    click(words('Retry'));

    expect(heard).toEqual(['Retry']);
  });

  it.each([false, true])('is the trigger\'s alone where a panel hangs from it, open or not (%s), and the pressable is a button of its own', (open) => {
    mount(new Pressable(new Anchored(button('Pin'), new Text('Choose one'), 'bottomStart', null, 4, open), () => heard.push('row')));

    click(words('Pin'));

    expect(heard).toEqual(['Pin']);
    expect(host.querySelector('.eq-pressable')!.getAttribute('role')).toBe('button');
  });

  it('is both\'s where the one link has a tooltip, which hangs from it', () => {
    mount(new Pressable(new Tooltip(new Link('/help', new Text('Help')), new Text('Opens the manual')), () => heard.push('close')));

    expect(click(words('Help'))).toBe(true);
    expect(heard).toEqual(['close']);
  });

  it('is the control\'s alone that stands in the one link a pressable holds', () => {
    mount(new Pressable(new Link('/help', beside(button('Pin'))), () => heard.push('close')));

    expect(click(words('Pin'))).toBe(false);
    expect(heard).toEqual(['Pin']);
    expect(click(words('Report.pdf'))).toBe(true);
    expect(heard).toEqual(['Pin', 'close']);
  });

  it('is the link\'s around a button with nothing to run, and not the row\'s around the link', () => {
    mount(new Pressable(beside(new Link('/help', beside(silent('Help')))), () => heard.push('row')));

    expect(click(words('Help'))).toBe(true);
    expect(heard).toEqual([]);
  });

  it('is the field\'s that stands in a row', () => {
    mount(new Pressable(beside(new TextEntry('', () => {}, 'City')), () => heard.push('row')));

    click(host.querySelector('input')!);
    expect(heard).toEqual([]);
  });

  it('is the field\'s that is all a pressable holds, which is no link to follow', () => {
    mount(new Pressable(new TextEntry('', () => {}, 'City'), () => heard.push('around')));

    click(host.querySelector('input')!);
    expect(heard).toEqual([]);
  });

  it('is a sentence\'s link\'s alone, though the link is all the sentence says', () => {
    const sentence = Object.assign(new Text(''), { spans: [new TextRun('Help', null, false, { destination: '/help' } as never)] });
    mount(new Pressable(sentence, () => heard.push('around')));

    expect(click(words('Help'))).toBe(true);
    expect(heard).toEqual([]);
  });

  it('is the pressable\'s around a disabled one that holds one link, which is followed', () => {
    const between = new Pressable(new Link('/help', new Text('Help')), () => heard.push('between'), { disabled: true } as never);
    mount(new Pressable(between, () => heard.push('close')));

    expect(click(words('Help'))).toBe(true);
    expect(heard).toEqual(['close']);
  });

  it('is a drawing shape\'s that is a control', () => {
    const map = new Drawing(new VectorDrawing(0, 0, 100, 100, [
      new VectorShape('M0 0 L100 0 L0 100 Z', VectorPaint.solid({ r: 0, g: 0, b: 0, a: 255 }), undefined, undefined, undefined, undefined,
        { label: 'Porto', onPressed: () => heard.push('Porto') }),
    ]), 200);
    mount(new Pressable(beside(map), () => heard.push('row')));

    click(host.querySelector('.eq-shape')!);
    expect(heard).toEqual(['Porto']);
  });

  it('is the control\'s inside a link, which is not followed, and the link\'s beside it', () => {
    mount(new Link('/orders', beside(button('Pin'))));

    expect(click(words('Pin'))).toBe(false);
    expect(heard).toEqual(['Pin']);
    expect(click(words('Report.pdf'))).toBe(true);
    expect(heard).toEqual(['Pin']);
  });

  it('is the field\'s inside a link, which is not followed', () => {
    mount(new Link('/orders', beside(new TextEntry('', () => {}, 'City'))));

    expect(click(host.querySelector('input')!)).toBe(false);
    expect(click(words('Report.pdf'))).toBe(true);
  });

  it('is the row\'s around a link whose press is on the row, and the link around the row is not followed', () => {
    mount(new Link('/orders', beside(new Pressable(beside(new Text('Open')), () => heard.push('row')))));

    expect(click(words('Open'))).toBe(false);
    expect(heard).toEqual(['row']);
  });

  it('is both\'s though the control is replaced by its own press, or one with nothing to run stands between', () => {
    mount(new Pressable(new Box(new BoxStyle({}), button('Remove')), () => heard.push('around')));
    // Between two listeners of a person's click the browser runs what waits, and the page is drawn again.
    const box = words('Remove').closest('button')!.parentElement!;
    box.addEventListener('click', () => box.replaceChildren(document.createElement('button')));
    click(words('Remove'));
    expect(heard).toEqual(['Remove', 'around']);

    host.remove();
    mount(new Pressable(new Pressable(button('Pin'), null as never), () => heard.push('outer')));
    click(words('Pin'));
    expect(heard).toEqual(['Pin', 'outer']);
  });

  it('is the menu\'s item\'s whose content is a link, through the row the menu draws it in', () => {
    mount(new ListItem(new Link('/help', new Text('Help')) as never, null, () => heard.push('row')));

    expect(click(words('Help'))).toBe(true);
    expect(heard).toEqual(['row']);
  });

  it('is a reader\'s on a pressable around one link, which is followed too, and a pointer\'s beside the link is not', () => {
    mount(new Pressable(new Box(new BoxStyle({ padding: EdgeInsets.all(8) }), new Link('/help', new Text('Help'))), () => heard.push('close')));
    const around = host.querySelector('.eq-pressable')!;
    const followed: boolean[] = [];
    host.addEventListener('click', (event) => (event.target as Element).closest('a') && followed.push(!event.defaultPrevented));

    around.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, detail: 0 }));
    expect([heard, followed]).toEqual([['close'], [true]]);
    click(around);
    expect([heard, followed]).toEqual([['close', 'close'], [true]]);

    // One with nothing to run hears no click, and follows its link as well.
    host.remove();
    mount(new Pressable(new Row(8).with(new Link('/help', new Text('Help'))), null as never));
    host.addEventListener('click', (event) => heard.push((event.target as Element).localName));
    host.querySelector('.eq-pressable')!.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, detail: 0 }));
    expect(heard).toEqual(['a']);

    // Of a row that begins with a link, a reader asks for the row.
    host.remove();
    mount(new Pressable(new Row(8).with(new Link('/help', new Text('Help'))).with(new Text('Report.pdf')), () => heard.push('row')));
    host.addEventListener('click', (event) => heard.push((event.target as Element).localName));
    host.querySelector('.eq-pressable')!.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, detail: 0 }));
    expect(heard).toEqual(['row', 'span']);
  });

  it('is heard by an element the page writes by hand, whoever\'s it is', () => {
    const card = new DynamicElement({ tagName: 'section', onClick: () => heard.push('section'), children: [button('Pin')] } as never);
    mount(card);

    click(words('Pin'));

    expect(heard).toEqual(['Pin', 'section']);
  });

  it('is what a link holds that keeps it: a field drawn later, a surface of code, a panel and a dialog, and no box of the page\'s own', async () => {
    let edit = () => {};
    class Name extends StatefulComponent {
      private editing = false;
      build() {
        edit = () => this.setState(() => (this.editing = true));
        return (this.editing ? new TextEntry('', () => {}, 'City') : new Text('Porto')) as never;
      }
    }
    mount(new Link('/orders', beside(new Name())));
    edit();
    await Promise.resolve();
    expect(click(host.querySelector('input')!), 'a field').toBe(false);

    const link = host.querySelector('a')!;
    const held = (markup: string) => {
      const box = document.createElement('div');
      box.innerHTML = markup;
      link.appendChild(box);
      return click(box.querySelector('i') ?? box.firstElementChild!);
    };
    expect(held('<div data-eq-code><i></i></div>'), 'code').toBe(false);
    expect(held('<div data-eq-sheet><i></i></div>'), 'cells').toBe(false);
    expect(held('<div class="eq-anchor-panel"><i></i></div>'), 'a panel').toBe(false);
    expect(held('<div class="eq-overlay"><i></i></div>'), 'a dialog').toBe(false);
    expect(held('<div class="eq-anchor-panel"><a href="/other"><i></i></a></div>'), 'a link in the panel').toBe(true);
    for (const type of ['checkbox', 'radio', 'file', 'color'])
      expect(held(`<input type="${type}">`), `a ${type}, which acts by itself`).toBe(true);
    const middle = new MouseEvent('auxclick', { bubbles: true, cancelable: true, button: 1 });
    expect(link.querySelector('.eq-anchor-panel i')!.dispatchEvent(middle), 'the middle button, which opens a tab').toBe(false);
    expect(click(words('Report.pdf')), 'the link').toBe(true);

    // The app's router reads the default on the document, whichever of the two began to listen first.
    const prevented: boolean[] = [];
    const router = (event: Event): void => void prevented.push(event.defaultPrevented);
    document.addEventListener('click', router);
    click(link.querySelector('input')!);
    document.removeEventListener('click', router);
    expect(prevented, 'the router').toEqual([true]);
  });

  it('keeps its default in a field that stands in no link, and in a link the page writes by hand', () => {
    mount(new Row(8).with(new Link('/help', new Text('Help'))).with(new TextEntry('', () => {}, 'City')));
    expect(click(host.querySelector('input')!)).toBe(true);

    const own = document.createElement('a');
    own.href = '/own';
    own.innerHTML = '<input>';
    host.appendChild(own);
    expect(click(own.firstElementChild!)).toBe(true);
  });

  it('is no control\'s around what stands over the page from inside it', () => {
    mount(new Pressable(beside(new Text('Open')), () => heard.push('row')));
    const panel = document.createElement('div');
    panel.className = 'eq-anchor-panel';
    words('Open').parentElement!.appendChild(panel);

    click(panel);
    expect(heard).toEqual([]);
  });

  it('leaves the keyboard where it is in an item that may not take it, but for a field', () => {
    const item = (content: unknown) => new Pressable(beside(content), () => heard.push('item'), { role: 'menuItem', canRequestFocus: false } as never);
    mount(new Row(8).with(item(button('Pin'))).with(item(new TextEntry('', () => {}, 'City'))));
    const down = (on: Element) => on.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true }));

    expect(down(words('Pin'))).toBe(false);
    click(words('Pin'));
    expect(heard).toEqual(['Pin']);
    expect(down(host.querySelector('input')!), 'the caret goes where the field was pressed').toBe(true);
    expect(down(words('Report.pdf'))).toBe(false);
  });
});
