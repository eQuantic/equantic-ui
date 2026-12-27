import { effectiveStyle } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { photonTheme } from './design-system.generated';
import { Box, BoxStyle, Column, Pressable, Row, Spacer, Text, VisualNode } from './vocabulary';
import { WebFrame } from './web-frame-node';
import { ColorToken, CornerRadii, EdgeInsets, SizeValue, Space, WebContent } from './value-types';
import { Avatar } from './components/Avatar';
import { ComponentContext } from './photon-context';
import { hydrate, type HydrationSpec } from '../utils/hydrate';

describe('vocabulary value types', () => {
  it('normalizes raw numbers to fixed sizes (the C# implicit float→SizeValue)', () => {
    const style = new BoxStyle({ width: 120, height: SizeValue.fill });
    expect(style.width).toEqual(SizeValue.fixed(120));
    expect(style.height?.kind).toBe('fill');
  });

  it('CornerRadii single argument is the uniform overload', () => {
    expect(new CornerRadii(10)).toMatchObject({
      topLeft: 10,
      topRight: 10,
      bottomRight: 10,
      bottomLeft: 10,
    });
    expect(new CornerRadii(1, 2, 3, 4)).toMatchObject({
      topLeft: 1,
      topRight: 2,
      bottomRight: 3,
      bottomLeft: 4,
    });
  });

  it('EdgeInsets.symmetric maps (horizontal, vertical) like the C# factory', () => {
    const insets = EdgeInsets.symmetric(16, 4);
    expect([insets.start, insets.top, insets.end, insets.bottom]).toEqual([16, 4, 16, 4].map((side) => Space.fromFloat(side)));
  });

  it('ColorToken.withOpacity scales alpha byte-rounded on both modes', () => {
    const token = new ColorToken(
      { r: 0, g: 80, b: 160, a: 255 },
      { r: 92, g: 162, b: 232, a: 255 },
    );
    const disabled = token.withOpacity(0.38);
    expect(disabled.light.a).toBe(97); // round(255 × 0.38)
    expect(disabled.dark.a).toBe(97);
    expect(disabled.light.r).toBe(0);
  });

  it('Spacer.fixed is rigid, plain Spacer is flexible', () => {
    expect(Spacer.fixed(24)).toMatchObject({ flex: 0, fixedLength: Space.fromFloat(24) });
    expect(new Spacer()).toMatchObject({ flex: 1, fixedLength: Space.fromFloat(0) });
  });

  it('Row cross defaults to center, Column to stretch (spec A2)', () => {
    expect(new Row().cross).toBe('center');
    expect(new Column().cross).toBe('stretch');
  });
});

describe('vocabulary self-lowering (render)', () => {
  it('a Box renders itself to the cross-pinned style string', () => {
    // The SAME literal WebRealizerTests.Box_ExactStyleString_CrossPin (C#) and lowering.spec.ts pin.
    const box = new Box(
      new BoxStyle({
        width: 120,
        height: 40,
        padding: EdgeInsets.symmetric(16, 0),
        background: photonTheme.colors('primary').base,
        cornerRadius: new CornerRadii(10),
        borderWidth: 1,
        borderColor: photonTheme.borderStrong,
      }),
    );

    const node = box.render();
    expect(node.tag).toBe('div');
    expect(effectiveStyle(node)).toBe(
      'background-color: light-dark(#0050a0, #76baff); border-radius: 10px; border: 1px solid light-dark(#c9ced6, #4c5664); flex-shrink: 0; height: 40px; padding: 0 16px 0 16px; width: 120px',
    );
    // border-box and a target by the layout box's class, whose rule the theme's stylesheet states once (#2283).
    expect(node.attributes['class']?.split(' ')[0]).toBe('eq-box');
  });

  // #614: a Text with no colour writes none, and inherits the foreground above it or the document's.
  it('Text without a color writes none, and inherits it', () => {
    const node = new Text('hello').render();
    expect(effectiveStyle(node)).not.toMatch(/(^|[^-\w])color:/);
  });

  // A web component is no node of the vocabulary (C# `HtmlElement` is an `IComponent` and no
  // `VisualNode`), so no C# tree can hold one. Handed to the lowering as its ROOT it still renders
  // itself (node-kinds.spec.ts); nested in a tree, the element engine that builds the tree meets an
  // object with no kind and refuses it by saying so, rather than drawing a gap where it stood.
  it('a web Component nested in an abstract tree is refused by the engine that builds it', () => {
    const legacy = {
      render(): HtmlNode {
        return { tag: 'em', attributes: {}, events: {}, children: [] };
      },
    };
    const row = new Row(0);
    row.add(legacy as never);
    expect(() => row.render()).toThrow(/no child slots for a 'undefined' node/);
  });

  it('Pressable renders a neutralized button and wires onPressed to click', () => {
    let fired = false;
    const pressable = new Pressable(new Text('Go'), () => {
      fired = true;
    });
    const node = pressable.render();
    expect(node.tag).toBe('button');
    (node.events.click as () => void)();
    expect(fired).toBe(true);
  });
});

describe('FlexNode config survives construction (ES2022 field order)', () => {
  // Regression: derived `cross` field initializers ran AFTER super() and overwrote the config's
  // explicit value — every transpiled `new Row(gap, { cross: 'stretch' })` silently fell back to
  // the per-kind default, diverging hydration classes from SSR (caught by the e2e identity test).
  it('Row keeps an explicit cross from the ctor config', () => {
    expect(new Row(8, { cross: 'stretch' }).cross).toBe('stretch');
    expect(new Row(8).cross).toBe('center');
  });

  it('Column keeps an explicit cross from the ctor config', () => {
    expect(new Column(8, { cross: 'center' }).cross).toBe('center');
    expect(new Column(8).cross).toBe('stretch');
  });
});

describe('transpiled components carry C#’s implicit value-type defaults', () => {
  // Regression (the motion family's half of the same e2e identity failure): an unset C# enum property
  // is its ZERO member, but the emitted class left it `undefined` — so `status === 'none'`, true on the
  // server, took the other branch after hydration and every Avatar grew a presence dot the SSR never
  // emitted. eqc now seeds the zero member in the constructor; an explicit value still wins.
  it('an omitted enum property defaults to its zero member, not undefined', () => {
    expect(new Avatar(VisualNode.fromString('AB')).status).toBe('none');
    expect(new Avatar(VisualNode.fromString('AB'), 'small').status).toBe('none');
  });

  it('an explicitly supplied enum value still wins', () => {
    expect(new Avatar(VisualNode.fromString('AB'), 'small', 'Ana', null, null, 'online').status).toBe('online');
  });

  it('the default keeps the presence dot OFF, matching the SSR tree', () => {
    // With status defaulted to 'none' the build returns the bare circle (a Box); a leaked `undefined`
    // wrapped it in a Stack + Positioned dot instead — the exact extra elements the e2e diff showed.
    const built = new Avatar(VisualNode.fromString('AB')).build(
      new ComponentContext(photonTheme) as unknown as Parameters<Avatar['build']>[0],
    ) as unknown as {
      nodeKind: string;
    };
    expect(built.nodeKind).toBe('box');
  });
});

describe('WebFrame content', () => {
  // C#'s `default(WebContent)` is a real state — a frame that draws neither `src` nor `srcdoc` —
  // and the compiler lowers a default struct to `undefined` like any other. So a page writing
  // `new WebFrame(default, "Empty")` emits `new WebFrame(undefined, 'Empty')`, and without this the
  // field holds `undefined` behind a `WebContent` annotation: reading `.value` throws, and the two
  // sides disagree about a state C# answers `""`/`false` for.
  it('normalizes an absent content the way C# answers default(WebContent)', () => {
    const frame = new WebFrame(undefined as unknown as WebContent, 'Empty');

    expect(frame.content.value).toBe('');
    expect(frame.content.isInline).toBe(false);
  });

  it('keeps the content it is given', () => {
    expect(new WebFrame(WebContent.url('/x'), 'X').content).toEqual(WebContent.url('/x'));
    expect(new WebFrame(WebContent.document('<p>a</p>'), 'A').content.isInline).toBe(true);
  });

  // The C# keeps the text in a private field, which the wire does not write: it writes `Value`, which the twin holds.
  it('is made again from what the server writes of it', () => {
    const wire = { value: '<p>a</p>', isInline: true };
    const content = hydrate(wire, { of: WebContent, members: {} } as unknown as HydrationSpec);

    expect(content).toBeInstanceOf(WebContent);
    expect(content).toEqual(WebContent.document('<p>a</p>'));
  });

  // The factory hands every parameter over, the ones a page left out as undefined.
  it('keeps square corners when its factory was given none', () => {
    const frame = new WebFrame(WebContent.url('/x'), 'X', { cornerRadius: undefined });

    expect(frame.cornerRadius.isZero).toBe(true);
  });
});

// C# twin: Text.PlainContent. A twin a component reads must carry the member, or the transpiled component reads
// undefined in the browser with every type check green: a field's error read as empty and never shown (#1609).
describe("a text's plain content", () => {
  it('is its content, or its runs joined when it is built from runs', () => {
    expect(new Text('Billing email').plainContent).toBe('Billing email');
    const styled = new Text('', null, null, null, null, false, false, null, 0, false, false, [{ content: 'Billing ' }, { content: 'email' }] as never);
    expect(styled.content).toBe('');
    expect(styled.plainContent).toBe('Billing email');
  });
});
