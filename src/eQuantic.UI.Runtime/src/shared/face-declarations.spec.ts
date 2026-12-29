import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FontFamily, FontFile } from './value-types';
import type { VisualNodeValue } from './nodes';

/** A face the document holds, as the font set reports it. */
interface Face {
  family: string;
  style: string;
  weight: string;
  status: string;
}

/** The document's font set, which a test fills and fails: the engine's own reads `@font-face` rules. */
class FakeFonts {
  readonly faces = new Set<Face>();
  private readonly failures: ((event: { fontfaces: Face[] }) => void)[] = [];

  forEach(visit: (face: Face) => void): void {
    this.faces.forEach((face) => visit(face));
  }

  addEventListener(type: string, listener: (event: { fontfaces: Face[] }) => void): void {
    if (type === 'loadingerror') this.failures.push(listener);
  }

  fail(face: Face): void {
    this.failures.forEach((listener) => listener({ fontfaces: [face] }));
  }
}

/** The `@font-face` rules of the document, by the family they declare and the file they ask for. */
function declaredRules(): string[][] {
  const rules: string[][] = [];
  for (const sheet of Array.from(document.styleSheets))
    for (const rule of Array.from(sheet.cssRules) as CSSFontFaceRule[])
      if (rule.cssText.startsWith('@font-face'))
        rules.push([rule.style.getPropertyValue('font-family').replace(/"/g, ''), rule.style.getPropertyValue('src')]);
  return rules;
}

/**
 * A family a page names outside the theme is declared in the document the first time the runtime sets or
 * measures text in it (#1056), as the server declares it in the head of a page it renders: once, left to
 * the server when the document has it, and taken back whole when a file fails to load, whoever declared
 * it, with the pages that measured in it rebuilt.
 */
describe('the faces of a family a page names', () => {
  let fonts: FakeFonts;
  /** The files the server has no file for: a HEAD to one answers 404. */
  let missing: Set<string>;
  /** The answers the declarations were handed, each with whether it was read to its end. */
  let answers: { url: string; read: boolean }[];
  /** Whether reading an answer fails, as a connection dropped after the status would. */
  let unreadable: boolean;

  beforeEach(() => {
    vi.resetModules();
    fonts = new FakeFonts();
    missing = new Set();
    answers = [];
    unreadable = false;
    Object.defineProperty(document, 'fonts', { configurable: true, value: fonts });
    vi.stubGlobal('fetch', (url: string) => {
      const answer = { url, read: false };
      answers.push(answer);
      return Promise.resolve({
        ok: !missing.has(url),
        text: () => {
          if (unreadable) return Promise.reject(new TypeError('network error'));
          answer.read = true;
          return Promise.resolve('');
        },
      });
    });
  });

  afterEach(() => {
    delete (document as { fonts?: unknown }).fonts;
    document.querySelectorAll('style').forEach((element) => element.remove());
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  /** Lets the HEADs a declaration asks first settle. */
  const settled = () => new Promise((resolve) => setTimeout(resolve, 0));

  const probe = (name: string) =>
    new FontFamily(name, [new FontFile('Acme.App', 'eQuantic.UI.Fonts/Probe Sans.ttf', 200, 800), new FontFile('Acme.App', 'eQuantic.UI.Fonts/Probe-Italic.otf', 400, 400, true)]);

  /** A style element as the server writes the page's faces in its head. */
  const serverDeclares = (name: string) => {
    const element = document.createElement('style');
    element.id = 'eq-faces';
    element.textContent =
      `@font-face { font-family: "${name}"; src: url("/_equantic/fonts/0123456789abcdef.ttf") format("truetype"); font-weight: 400; font-style: normal; font-display: swap; }\n` +
      `@font-face { font-family: "${name}"; src: url("/_equantic/fonts/fedcba9876543210.ttf") format("truetype"); font-weight: 400; font-style: italic; font-display: swap; }`;
    document.head.appendChild(element);
  };

  it('declares each file once, as the server writes it, asked for by its identity', async () => {
    const { declareFamily } = await import('./face-declarations');

    declareFamily(probe('Probe A'));
    declareFamily(probe('Probe A'));
    await settled();

    expect(declaredRules()).toEqual([
      ['Probe A', 'url("/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe%20Sans.ttf") format("truetype")'],
      ['Probe A', 'url("/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe-Italic.otf") format("opentype")'],
    ]);
  });

  /** A list class of the app's own, as eqc writes one: it is walked, and has no length and no index (#2852). */
  it('declares the files of a family that was handed a list class of the app', async () => {
    const { declareFamily } = await import('./face-declarations');
    const files = probe('Probe L').files;
    const list = { count: files.length, item: (index: number) => files[index], [Symbol.iterator]: () => files[Symbol.iterator]() };

    declareFamily(new FontFamily('Probe L', list as unknown as FontFile[]));
    declareFamily(new FontFamily('Probe M', { count: 0, *[Symbol.iterator]() {} } as unknown as FontFile[]));
    await settled();

    expect(declaredRules()).toEqual([
      ['Probe L', 'url("/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe%20Sans.ttf") format("truetype")'],
      ['Probe L', 'url("/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe-Italic.otf") format("opentype")'],
    ]);
  });

  /** A family is marked as seen once it has a file: one whose list was empty is asked again (#2852). */
  it('declares a family whose list was filled after it was first drawn', async () => {
    const { declareFamily } = await import('./face-declarations');
    const files: FontFile[] = [];
    const family = new FontFamily('Probe N', files);

    declareFamily(family);
    files.push(probe('Probe N').files[0]);
    declareFamily(family);
    await settled();

    expect(declaredRules()).toEqual([
      ['Probe N', 'url("/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe%20Sans.ttf") format("truetype")'],
    ]);
  });

  /** The family is a CSS string, as in the server's rules: `new FontFace` reads its family argument as a
   * CSS name in one engine and as the name itself in another, so `Roboto+Mono` was two families. */
  it('writes the family as a CSS string, so a name such as Roboto+Mono is the one the server declares', async () => {
    const { declareFamily } = await import('./face-declarations');
    const inserted = vi.spyOn(CSSStyleSheet.prototype, 'insertRule');

    declareFamily(new FontFamily('Roboto+Mono', [new FontFile('Acme.App', 'eQuantic.UI.Fonts/RobotoMono.ttf', 400, 400)]));
    await settled();

    expect(inserted.mock.calls[0][0]).toContain('font-family: "Roboto+Mono";');
  });

  it('leaves a family the document has to the declaration the server wrote', async () => {
    const { declareFamily } = await import('./face-declarations');
    fonts.faces.add({ family: '"Probe B"', style: 'normal', weight: '400', status: 'unloaded' });

    declareFamily(probe('Probe B'));

    expect(declaredRules()).toEqual([]);
  });

  it('takes a family the server declared back whole when one of its files fails, naming the file', async () => {
    const { watchFaces } = await import('./face-declarations');
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    serverDeclares('Probe C');
    watchFaces();

    fonts.fail({ family: 'Probe C', style: 'italic', weight: '400', status: 'error' });

    expect(declaredRules()).toEqual([]);
    expect(warn).toHaveBeenCalledWith(expect.stringContaining('/_equantic/fonts/fedcba9876543210.ttf'));
  });

  it('takes back a family whose file failed before the runtime was there to hear it', async () => {
    const { watchFaces } = await import('./face-declarations');
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    serverDeclares('Probe D');
    fonts.faces.add({ family: 'Probe D', style: 'normal', weight: '400', status: 'error' });

    watchFaces();

    expect(declaredRules()).toEqual([]);
  });

  /** A page that measured text in a face that loaded, the upright, measures the fallback again when the
   * family is taken back over its italic: the text falls back, and a caret would sit on the face's columns. */
  it('rebuilds each page that measured in a family it takes back, once', async () => {
    const { declareFamily, dependOnFamily } = await import('./face-declarations');
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    const rebuild = vi.fn();
    const family = probe('Probe E');
    declareFamily(family);
    await settled();
    dependOnFamily(family, rebuild);
    dependOnFamily(family, rebuild);

    fonts.fail({ family: 'Probe E', style: 'italic', weight: '400', status: 'error' });

    expect(rebuild).toHaveBeenCalledTimes(1);
    expect(declaredRules()).toEqual([]);
  });

  /** A measure in the theme's own face, a code block's columns among them, names no family: it reads the
   * stack the theme's stylesheet declares. Taken back, the theme's family falls back too, and the page
   * measures again (Copilot's second review of #1077). */
  it("rebuilds a page that measured in the theme's own face when that family is taken back", async () => {
    const { watchFaces } = await import('./face-declarations');
    const { measurePhotonText, setPhotonTheme, getPhotonTheme } = await import('./photon-context');
    const { setPassInvalidator } = await import('./pass-invalidator');
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      font: '',
      measureText: (text: string) => ({ width: text.length * 7 }),
    } as unknown as CanvasRenderingContext2D);
    setPhotonTheme({ ...getPhotonTheme(), monoFamily: probe('Probe Mono') });
    watchFaces();
    const rebuild = vi.fn();

    setPassInvalidator(rebuild);
    measurePhotonText('let x = 1;', { size: 13, lineHeight: 20, weight: 'regular', tracking: 0, mono: true });
    setPassInvalidator(null);
    fonts.fail({ family: 'Probe Mono', style: 'italic', weight: '400', status: 'error' });

    expect(rebuild).toHaveBeenCalledTimes(1);
  });

  // The two places a page meets a family: the text it lowers and the text it measures, each before the
  // other may run, so each declares it.
  it('declares the family a text names when it is lowered, and when it is measured', async () => {
    // The modules were reset, so the runtime is loaded again as the bundle loads it: the lowering
    // builds through the element engine its export barrel registers (element-engine.ts).
    await import('./runtime-exports');
    const { lowerVisualNode } = await import('./lowering');
    const { measurePhotonText } = await import('./photon-context');
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      font: '',
      measureText: (text: string) => ({ width: text.length * 7 }),
    } as unknown as CanvasRenderingContext2D);
    const white = { r: 255, g: 255, b: 255, a: 255 };
    const text = {
      nodeKind: 'text',
      content: 'Handgloves',
      role: 'bodyM',
      styleOverride: { size: 17, lineHeight: 22, weight: 'regular', tracking: 0, family: probe('Probe F') },
    } as unknown as VisualNodeValue;

    lowerVisualNode(text, { textPrimary: { light: white, dark: white } } as never);
    measurePhotonText('Handgloves', { size: 17, lineHeight: 22, weight: 'regular', tracking: 0, family: probe('Probe G') });
    await settled();

    expect(new Set(declaredRules().map(([family]) => family))).toEqual(new Set(['Probe F', 'Probe G']));
  });

  /** The server declares a family only when it can read every file of it, and a browser asks for a cut
   * only when text is set in it: a missing italic on a page of upright text would never fail, so every
   * file is asked for first (Copilot's third review of #1077). */
  it('declares a family only when every file of it is there, an unused italic included', async () => {
    const { declareFamily } = await import('./face-declarations');
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    missing.add('/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe-Italic.otf');

    declareFamily(probe('Probe H'));
    await settled();

    expect(declaredRules()).toEqual([]);
    expect(warn).toHaveBeenCalledWith(expect.stringContaining('eQuantic.UI.Fonts/Probe-Italic.otf'));
  });

  /** Chromium cancels a request whose answer is left unread and reports it aborted, on a page that never
   * left: every file's HEAD is read to its end, empty as it is, the missing file's too (#2385). */
  it('reads the answer of every file it asks for to its end, a missing one included', async () => {
    const { declareFamily } = await import('./face-declarations');
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    missing.add('/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe-Italic.otf');

    declareFamily(probe('Probe R'));
    await settled();

    expect(answers).toEqual([
      { url: '/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe%20Sans.ttf', read: true },
      { url: '/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe-Italic.otf', read: true },
    ]);
  });

  it('judges an answer it could not read to its end by its status', async () => {
    const { declareFamily } = await import('./face-declarations');
    unreadable = true;

    declareFamily(probe('Probe S'));
    await settled();

    expect(new Set(declaredRules().map(([family]) => family))).toEqual(new Set(['Probe S']));
  });

  it('still refuses a family whose missing file it could not read to its end', async () => {
    const { declareFamily } = await import('./face-declarations');
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    unreadable = true;
    missing.add('/_equantic/fonts/Acme.App/eQuantic.UI.Fonts/Probe-Italic.otf');

    declareFamily(probe('Probe T'));
    await settled();

    expect(declaredRules()).toEqual([]);
    expect(warn).toHaveBeenCalledWith(expect.stringContaining('eQuantic.UI.Fonts/Probe-Italic.otf'));
  });

  it('rebuilds a page that measured before the family was declared, once it is', async () => {
    const { declareFamily, dependOnFamily } = await import('./face-declarations');
    const rebuild = vi.fn();
    const family = probe('Probe I');

    dependOnFamily(family, rebuild);
    declareFamily(family);
    await settled();

    expect(rebuild).toHaveBeenCalledTimes(1);
  });

  /** A family named without files may still set text in a face the document declared for another
   * reference of it, and a family is taken back by name (Copilot's third review of #1077). */
  it('rebuilds a page that measured in a family named without files when the face of it is taken back', async () => {
    const { watchFaces } = await import('./face-declarations');
    const { measurePhotonText } = await import('./photon-context');
    const { setPassInvalidator } = await import('./pass-invalidator');
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      font: '',
      measureText: (text: string) => ({ width: text.length * 7 }),
    } as unknown as CanvasRenderingContext2D);
    serverDeclares('Brand Sans');
    watchFaces();
    const rebuild = vi.fn();

    setPassInvalidator(rebuild);
    measurePhotonText('Handgloves', { size: 17, lineHeight: 22, weight: 'regular', tracking: 0, family: new FontFamily('Brand Sans', []) });
    setPassInvalidator(null);
    fonts.fail({ family: 'Brand Sans', style: 'italic', weight: '400', status: 'error' });

    expect(rebuild).toHaveBeenCalledTimes(1);
  });

  /** A named family the machine does not have leaves the text to the theme's face behind it in the stack,
   * so the measure depends on the theme's family too (Copilot's third review of #1077). */
  it("rebuilds a page whose named family is not installed when the theme's family is taken back", async () => {
    const { watchFaces } = await import('./face-declarations');
    const { measurePhotonText, setPhotonTheme, getPhotonTheme } = await import('./photon-context');
    const { setPassInvalidator } = await import('./pass-invalidator');
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      font: '',
      measureText: (text: string) => ({ width: text.length * 7 }),
    } as unknown as CanvasRenderingContext2D);
    setPhotonTheme({ ...getPhotonTheme(), textFamily: probe('Probe Theme') });
    watchFaces();
    const rebuild = vi.fn();

    setPassInvalidator(rebuild);
    measurePhotonText('Handgloves', { size: 17, lineHeight: 22, weight: 'regular', tracking: 0, family: new FontFamily('Nowhere Sans', []) });
    setPassInvalidator(null);
    fonts.fail({ family: 'Probe Theme', style: 'italic', weight: '400', status: 'error' });

    expect(rebuild).toHaveBeenCalledTimes(1);
  });

  it('declares nothing for a family that ships no file', async () => {
    const { declareFamily } = await import('./face-declarations');

    declareFamily(new FontFamily('Georgia', []));

    expect(declaredRules()).toEqual([]);
  });
});
