import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { NODE_POPULATED, effectiveStyle, stateSelector, stateStyle } from './style-atomizer';
import { PartDiff, PartStyle, ThemeColor } from './theme-slots';
import { ContentStyle } from './content-style';
import { ColorToken, TypeScaling, TypeStyle } from './value-types';
import { CodeEditorController } from './components/CodeEditorController';
import { CodeGrid } from './components/CodeGrid';
import { CodeLanguages } from './components/CodeLanguages';
import { SheetController } from './components/SheetController';
import { CodeSurface } from './code-surface-node';
import { SheetSurface } from './sheet-surface-node';
import { Point, Size } from './value-types';
import { Box, BoxStyle, Column, Control, Simulated, StyleDiff, Text, TextEntry, type VisualChild } from './vocabulary';
import { getPhotonTheme } from './photon-context';

/**
 * A control's parts follow whether its entry holds text, and a state changes the type of the text a box hands down
 * (#3010), on the client lowering. The C# `PopulatedStateRealizerTests` pin the same on the realizer, and
 * `PopulatedStateNativeTests` the same scenarios on Photon.
 */
describe('a populated control', () => {
  const classes = (node: HtmlNode): string[] => (node.attributes['class'] ?? '').split(' ');
  const at = (node: HtmlNode, ...path: number[]): HtmlNode => path.reduce((held, i) => held.children[i] as HtmlNode, node);
  const inputs = (node: HtmlNode): HtmlNode[] =>
    node.tag === 'input' || node.tag === 'textarea'
      ? [node]
      : node.children.flatMap((child) => (typeof child === 'object' && child !== null && 'tag' in child ? inputs(child as HtmlNode) : []));
  const column = (...children: VisualChild[]): Column => {
    const made = new Column(0);
    made.children.push(...children);
    return made;
  };
  const type = new TypeStyle(12, 16, 'medium', 0, TypeScaling.fixed);
  const label = () => new BoxStyle({ height: 20, populated: new StyleDiff({ opacity: 0.5 }), content: new ContentStyle({ role: 'bodyL' }) });
  const depthOne =
    'html body :where(:is(.eq-control, .eq-control-disabled):is(.eq-populated, :not(.eq-unpopulated)'
    + ':has(.eq-entry:is(:not(:placeholder-shown), :autofill):not('
    + ':is(.eq-control, .eq-control-disabled) :is(.eq-control, .eq-control-disabled) *)))) .a:not(eq-none)';

  it('selects the control at its depth, as the server does', () => {
    expect(stateSelector(NODE_POPULATED + 1, 'a')).toBe(depthOne);
    expect(stateSelector(NODE_POPULATED + 2, 'a')).toContain('.eq-control-2:is(.eq-populated');
  });

  it('writes the family for a box in a control, and none outside every one', () => {
    expect(stateStyle(at(new Control(new Box(label())).render(), 0), NODE_POPULATED + 1)).toBe('opacity: 0.5');
    expect(stateStyle(new Box(label()).render(), NODE_POPULATED + 1)).toBe('');
  });

  it('says what the control says, and its depth where it is nested', () => {
    expect(classes(new Control(new Box(label()), false, true).render())).toContain('eq-populated');
    expect(classes(new Control(new Box(label()), false, false).render())).toContain('eq-unpopulated');
    const nested = at(new Control(new Box(new BoxStyle(), new Control(new Box(label())))).render(), 0, 0);
    expect(classes(nested)).toContain('eq-control-2');
    expect(stateStyle(at(nested, 0), NODE_POPULATED + 2)).toBe('opacity: 0.5');
  });

  it('lays a hover pictured in it over the populated diff, unless the control is disabled', () => {
    const drawn = (disabled: boolean) => {
      const box = new Box(Object.assign(label(), { hover: new StyleDiff({ opacity: 0.75 }) }));
      return stateStyle(at(new Control(new Simulated(1, box), disabled).render(), 0), NODE_POPULATED + 1);
    };
    expect(drawn(false)).toBe('opacity: 0.75');
    expect(drawn(true)).toBe('opacity: 0.5');
  });

  it('gives every entry in a control a placeholder, and an entry the ink around it', () => {
    // An empty one is none to a browser.
    const [empty] = inputs(new Control(new TextEntry('', null, null, '')).render());
    expect(empty.attributes['placeholder']).toBe(' ');
    const [entry] = inputs(new Control(new TextEntry('')).render());
    expect(entry.attributes['placeholder']).toBe(' ');
    expect(effectiveStyle(entry)).toContain('color: inherit');
    const [alone] = inputs(new TextEntry('').render());
    expect(alone.attributes['placeholder']).toBeUndefined();
  });

  it('says the resting type on a box whose states change it, which its texts inherit', () => {
    const style = new BoxStyle({ content: new ContentStyle({ role: 'bodyL' }), populated: new StyleDiff({ type }) });
    const box = at(
      new Control(new Box(style, column(new Text('Email'), new Text('own', 'bodyM')))).render(),
      0,
    );
    expect(classes(box)).toContain('eq-type-bodyl');
    expect(classes(at(box, 0, 0))).toContain('eq-type-inherit');
    expect(stateStyle(box, NODE_POPULATED + 1)).toContain('font-size: 12px');
  });

  // C# twin: `AClampedTextThatInheritsItsType_SaysHowFarItsInkGoes` (#3139).
  it('says how far the ink of a clamped text goes where it inherits its type', () => {
    const clamped = (content: ContentStyle) => {
      const style = new BoxStyle({ content, populated: new StyleDiff({ type }) });
      const text = at(new Control(new Box(style, new Text('Email', null, null, 2))).render(), 0, 0);
      expect(classes(text)).toContain('eq-type-inherit');
      expect(classes(text)).toContain('eq-clamp');
      return effectiveStyle(text);
    };
    expect(clamped(new ContentStyle({ role: 'bodyL' }))).toContain('overflow-clip-margin: 0.15em');
    expect(clamped(new ContentStyle({ type: new TypeStyle(16, 18, 'regular') }))).toContain('overflow-clip-margin: 0.0875em');
  });

  it('keeps a placeholder the field draws, and a read-only entry answers no edit', () => {
    const [quiet] = inputs(
      new TextEntry('', null, null, 'name@example.com', false, false, null, false, null, 'text', null, null, false, 1, false).render(),
    );
    expect(quiet.attributes['placeholder']).toBe('name@example.com');
    expect(classes(quiet)).toContain('eq-quiet-placeholder');
    const readOnly = new TextEntry('Ada', () => {}, null, null, false, false, null, false, null, 'text', null, null, false, 1, true, true);
    const [held] = inputs(readOnly.render());
    expect(held.attributes['readonly']).toBe('');
    expect(held.events['input']).toBeUndefined();
  });

  it('keeps what being populated changes on a disabled control, in the disabled colours', () => {
    const ink = new ColorToken({ r: 10, g: 20, b: 30, a: 255 });
    const look = new PartStyle({ populated: new PartDiff({ foreground: ThemeColor.fromColorToken(ink) }) });
    const theme = getPhotonTheme();
    const dimmed = look.applyTo(new BoxStyle(), theme, 'primary', true).populated!.foreground;
    expect(dimmed).toEqual(ink.withOpacity(theme.disabledOpacity));
  });

  it('refuses a collapsed look that changes the type', () => {
    expect(() => new BoxStyle({ collapsed: new StyleDiff({ type }) })).toThrow(/Type/);
  });

  it('reads an entry\'s value alone, and no other input inside the control', () => {
    const editor = new CodeEditorController('var x', CodeLanguages.for('csharp'));
    editor.grid = new CodeGrid(new Point(12, 12), new Size(8, 18));
    // An input an app writes by hand: it shows no placeholder, and it is no entry of the control's.
    const checkbox: HtmlNode = { tag: 'input', attributes: { type: 'checkbox' }, events: {}, children: [] };
    const node = new Control(column(
      new TextEntry(''),
      new CodeSurface(new Text(''), editor),
      new SheetSurface(new Box(), new SheetController(20, 6)),
    )).render();
    node.children.push(checkbox);

    const made = (from: HtmlNode): Element => {
      const element = document.createElement(from.tag);
      for (const [name, value] of Object.entries(from.attributes)) element.setAttribute(name, value as string);
      for (const child of from.children)
        if (typeof child === 'object' && child !== null && 'tag' in child) element.appendChild(made(child as HtmlNode));
      return element;
    };
    const host = made(node);
    expect(host.querySelectorAll('input, textarea').length).toBe(4);

    // What the selector asks to show a value, less the pseudo-class that says it does.
    const [, shown] = stateSelector(NODE_POPULATED + 1, 'a').match(/:has\((.*?):is\(:not\(:placeholder-shown\)/)!;
    expect([...host.querySelectorAll(shown)].map((element) => element.getAttribute('class')))
      .toEqual([expect.stringContaining('eq-entry')]);
  });
});
