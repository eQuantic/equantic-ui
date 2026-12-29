import { effectiveStyle } from './style-atomizer';
import { afterEach, describe, expect, it } from 'vitest';
import { Card } from './components/Card';
import { TextInput } from './components/TextInput';
import { photonTheme } from './design-system.generated';
import { getAmbientTypeScale, getPhotonTheme, setPhotonDensity, setPhotonTheme } from './photon-context';
import { ColorToken, TypeScale } from './value-types';
import { Text, TextEntry } from './vocabulary';
import type { HtmlElement, HtmlNode } from '../core/types';
import { VisualNodeComponent } from './visual-node-component';
import { Checkbox } from './components/Checkbox';
import { StatelessComponent } from '../core/component';
import type { ComponentContext } from './photon-context';

/** Every declaration the node and its descendants take, for a probe that sits below the bridge's root. */
const stylesBelow = (node: HtmlNode): string =>
  [effectiveStyle(node), ...node.children.filter((c): c is HtmlNode => typeof c === 'object' && c !== null && 'tag' in c).map(stylesBelow)].join('; ');

afterEach(() => {
  setPhotonTheme(photonTheme);
  setPhotonDensity('comfortable');
});

/** Every pixel height the lowered tree declares, the node and all its descendants. */
function heights(node: HtmlNode): string[] {
  const own = effectiveStyle(node).match(/(?<![-\w])height: \d+px/g) ?? [];
  return [...own, ...node.children.flatMap(heights)];
}

function allStyles(node: HtmlNode): string[] {
  return [effectiveStyle(node), ...node.children.flatMap(allStyles)];
}

describe('a bridge at a text size its host stated (#343)', () => {
  // C# `MarkupHost.ScopeTypeScale` wrote `--eq-rem` on the root on the server: the client's render keeps it, or the text
  // shrinks back to the browser's own size when the page hydrates.
  it('writes the length 16dp of type becomes on its root, 16 times the factor, as the server did', () => {
    const node = new VisualNodeComponent(new Text('body'), undefined, TypeScale.proportional(1.3)).render();

    expect(effectiveStyle(node)).toContain('--eq-rem: 20.8px');
  });

  it('writes nothing at the platform default, or when none is stated: the theme declares 1rem', () => {
    expect(effectiveStyle(new VisualNodeComponent(new Text('body'), undefined, TypeScale.none).render())).not.toContain('--eq-rem');
    expect(effectiveStyle(new VisualNodeComponent(new Text('body')).render())).not.toContain('--eq-rem');
  });

  /** Draws the scale its context answers, as a component that computes a row's height from it does. */
  class ScaleReader extends StatelessComponent {
    build(context: ComponentContext) {
      return new Text(`built at ${context.typeScale.factor}`) as never;
    }
  }
  const builtAt = (theme: typeof photonTheme | undefined, scale: TypeScale | undefined) =>
    JSON.stringify(new VisualNodeComponent(new ScaleReader() as never, theme, scale).render());

  // The server builds the tree at the stated size whether the host stated a theme or not. The client took it only with a
  // theme, so its rows were computed at the page's size under text drawn at the bridge's.
  it.each([
    ['with no theme', undefined],
    ['with a theme', photonTheme],
  ])('builds its components at that size %s, and hands the ambient one back', (_, theme) => {
    const before = getAmbientTypeScale();

    expect(builtAt(theme, TypeScale.proportional(1.25))).toContain('built at 1.25');
    expect(getAmbientTypeScale()).toBe(before);
  });

  // A stated factor of 1 writes no size on the root, so its text is drawn at the one around it, and so are its rows.
  it.each([
    ['with no theme', undefined],
    ['with a theme', photonTheme],
  ])('builds at the size around it when it states a factor of 1, %s', (_, theme) => {
    setPhotonTheme(photonTheme, TypeScale.proportional(1.5));

    expect(builtAt(theme, TypeScale.none)).toContain('built at 1.5');
    expect(builtAt(theme, undefined)).toContain('built at 1.5');
  });
});

describe('VisualNodeComponent (the Core⇄Shared client bridge)', () => {
  it('renders an abstract subtree with the ambient theme — the SSR adapter parity pair', () => {
    const adapter = new VisualNodeComponent(new Card(new Text('body'), 'filled'));
    const node = adapter.render();

    expect(node.tag).toBe('div');
    expect(effectiveStyle(node)).toContain('border-radius: 14px');
    expect(effectiveStyle(node)).toContain('background-color: light-dark(#eff1f4, #1c232b)');
  });

  // A stateless twin renders itself from the ambient theme, so a bridge's own has to BE the ambient
  // one while it renders: the C# realizer builds the whole subtree in the theme it was given, and the
  // client drew the page's colours over the ones the server had drawn (#701).
  it('builds a stateless component in the theme it was given, and hands the ambient one back', () => {
    const green = new ColorToken({ r: 0, g: 128, b: 0, a: 255 });
    const before = getPhotonTheme();
    const node = new VisualNodeComponent(new Checkbox(false), { ...photonTheme, borderStrong: green }).render();

    expect(JSON.stringify(allStyles(node))).toContain('#008000');
    expect(getPhotonTheme()).toBe(before);
  });

  it('boot-time theme registration: setPhotonTheme swaps what the ambient lowering resolves', () => {
    const magenta = new ColorToken({ r: 255, g: 0, b: 255, a: 255 });
    setPhotonTheme({ ...photonTheme, textPrimary: magenta });
    expect(getPhotonTheme().textPrimary).toBe(magenta);

    // A field's ink is the REGISTERED theme's textPrimary. A Text with no colour writes none since
    // #614 and inherits the document's, so the theme is read where a node still asks it for a colour.
    const node = new VisualNodeComponent(new TextEntry('hello')).render();
    expect(stylesBelow(node)).toContain('color: #ff00ff');
  });

  // The C# is `VisualNodeComponent : HtmlElement`, so a Core page may hold one wherever an
  // HtmlElement fits and eqc emits that annotation. This case is checked by TSC rather than by the
  // expectation below it — the annotation IS the assertion, and the expectation only keeps vitest
  // from reporting an empty test. While the DOM surface sat on `Component` the twins agreed by
  // accident; the move down one class (#245) broke it, measured:
  //
  //   TS2739: Type 'VisualNodeComponent' is missing the following properties from type
  //           'HtmlElement': buildAttributes, buildEvents, htmlNode
  //
  // Mutation: put `extends Component` back on the mirror and this file stops type-checking.
  it('is an HtmlElement, because the C# type is one', () => {
    const asElement: HtmlElement = new VisualNodeComponent(new Text('hello'));
    expect(asElement.render().tag).toBe('span');
  });

  it('an explicit theme argument overrides the ambient one (the C# optional parameter)', () => {
    const custom = { ...photonTheme, textPrimary: new ColorToken({ r: 0, g: 128, b: 0, a: 255 }) };
    const node = new VisualNodeComponent(new TextEntry('hello'), custom).render();
    expect(stylesBelow(node)).toContain('color: #008000');
  });

  // A bridge given its OWN theme is still a part of this page, so what it composes lowers at the
  // page's density, as the C# twin builds every bridge at the request's (#623). A stateful component
  // expands with the bridge's own context, which was a bare `{ theme, typeScale }` with no density:
  // a large TextInput drew its Comfortable 48px field in a Compact page, where the server drew 40px
  // (found by Copilot on #688). The bridge without a theme, which reads the runtime's context, is
  // the control.
  it.each([
    ['without a theme', undefined],
    ['with an explicit theme', photonTheme],
  ])('lowers a stateful component %s at the page density, as the server does', (_, theme) => {
    setPhotonDensity('compact');
    const node = new VisualNodeComponent(new TextInput(''), theme).render();
    expect(heights(node)).toContain('height: 40px');
    expect(heights(node)).not.toContain('height: 48px');
  });
});
