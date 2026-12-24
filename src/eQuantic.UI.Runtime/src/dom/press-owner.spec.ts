/**
 * Whose press a click is (#2747): the innermost control's under it. The clicks are sent on what a pointer lands on and
 * bubble as the browser's do; that a browser sends the click of a disabled control to the link around it, follows a link by
 * itself and puts the caret in a field is `tests/e2e/tests/press-inside-a-press.spec.ts`'s to show.
 */
import { afterEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { ListItem } from '../shared/components/ListItem';
import { Switch } from '../shared/components/Switch';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { Box, BoxStyle, Drawing, Link, Pressable, Row, Text, TextEntry, TextRun, VectorDrawing, VectorPaint, VectorShape } from '../shared/vocabulary';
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
