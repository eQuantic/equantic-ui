import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  activeCulture,
  activeFormatData,
  addStrings,
  formatLocale,
  INVARIANT_FORMAT,
  installCulture,
  setCulture,
  setCultureCatalogLoader,
  setCultureFormatLoader,
  setCultureInvalidator,
  str,
  type CultureFormat,
} from './culture';
import { str as $eq$str } from './culture';

/** Track L W3: the culture atom and the rewritten-accessor lookup (C# twin: the SSR resolves the
 * same key through the real ResourceManager under the request culture — D4's identity bet). */
describe('culture atom', () => {
  beforeEach(() => {
    installCulture('', '', {});
    // No server behind these specs: a switch finds no format data unless a spec answers for it.
    setCultureFormatLoader(async () => null);
  });

  it('carries the PAIR — resources and formats are independent, exactly as .NET models them', () => {
    installCulture('pt-BR', 'en-US', {});
    expect(activeCulture()).toEqual({ ui: 'pt-BR', format: 'en-US' });
  });

  it('resolves a rewritten accessor against the installed catalog', () => {
    installCulture('pt-BR', 'pt-BR', { 'Strings/Hero.Title': 'Construa produtos' });
    expect(str('Strings', 'Hero.Title')).toBe('Construa produtos');
    expect($eq$str('Strings', 'Hero.Title')).toBe('Construa produtos');
  });

  it('a missing key renders the KEY and warns once — ugly, never blank, never thrown', async () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    setCultureCatalogLoader(async () => ({}));
    try {
      installCulture('pt-BR', 'pt-BR', {});
      expect(str('Strings', 'Hero.Title')).toBe('Hero.Title');
      // The whole catalog is asked for first (#1782): a key a page was not handed is no missing key yet.
      await new Promise((resolve) => setTimeout(resolve, 0));
      expect(str('Strings', 'Hero.Title')).toBe('Hero.Title');
      expect(str('Strings', 'Hero.Title')).toBe('Hero.Title');
      expect(warn).toHaveBeenCalledTimes(1);
    } finally {
      warn.mockRestore();
      setCultureCatalogLoader();
    }
  });

  it('a key the page was not handed is asked of the whole catalog once, and the tree drawn again (#1782)', async () => {
    const asked: string[] = [];
    const redraw = vi.fn();
    setCultureInvalidator(redraw);
    setCultureCatalogLoader(async (culture) => {
      asked.push(culture);
      return { 'Strings/Hero.Title': 'Construa produtos', 'Strings/Admin.Orders': 'Pedidos' };
    });
    try {
      installCulture('pt-BR', 'pt-BR', { 'Strings/Hero.Title': 'Construa produtos' });
      expect(str('Strings', 'Admin.Orders')).toBe('Admin.Orders');
      expect(str('Strings', 'Admin.Orders')).toBe('Admin.Orders');
      await new Promise((resolve) => setTimeout(resolve, 0));

      expect(asked).toEqual(['pt-BR']);
      expect(redraw).toHaveBeenCalledTimes(1);
      expect(str('Strings', 'Admin.Orders')).toBe('Pedidos');
    } finally {
      setCultureInvalidator(() => {});
      setCultureCatalogLoader();
    }
  });

  it("a navigation's strings join the active catalog (#1782)", () => {
    installCulture('pt-BR', 'pt-BR', { 'Strings/Hero.Title': 'Construa produtos' });
    addStrings({ 'Strings/Shop.Title': 'Nossos bolos' });
    expect(str('Strings', 'Hero.Title')).toBe('Construa produtos');
    expect(str('Strings', 'Shop.Title')).toBe('Nossos bolos');
  });

  it("the SDK's own strings fall back to built-in English rather than to raw keys", () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    try {
      // No catalog at all — a page mounted without the server bridge (a test host, the
      // playground). The chrome must still read as words, and quietly: this fallback is the
      // designed path, not a missing translation.
      expect(str('SdkResources', 'SearchPlaceholder')).toBe('Search…');
      expect(str('SdkResources', 'Find')).toBe('Find');
      expect(warn).not.toHaveBeenCalled();
    } finally {
      warn.mockRestore();
    }
  });

  it("an app's translation of an SDK string beats the built-in neutral", () => {
    installCulture('pt-BR', 'pt-BR', { 'SdkResources/Find': 'Localizar' });
    expect(str('SdkResources', 'Find')).toBe('Localizar');
  });

  it('an SDK key that exists in NO resx still degrades to the key', () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    try {
      expect(str('SdkResources', 'NotAKey')).toBe('NotAKey');
      expect(warn).toHaveBeenCalledTimes(1);
    } finally {
      warn.mockRestore();
    }
  });

  it('setCulture fetches the catalog, swaps it and invalidates the tree — no reload (D6)', async () => {
    const asked: string[] = [];
    setCultureCatalogLoader(async (culture) => {
      asked.push(culture);
      return culture === 'es' ? { 'Strings/Hero.Title': 'Construye productos' } : null;
    });
    let renders = 0;
    setCultureInvalidator(() => renders++);

    installCulture('en', 'en', { 'Strings/Hero.Title': 'Build products' });
    await setCulture('es');

    expect(asked).toEqual(['es']);
    expect(activeCulture()).toEqual({ ui: 'es', format: 'es' });
    expect(str('Strings', 'Hero.Title')).toBe('Construye productos');
    expect(renders).toBe(1);
  });

  describe('the catalogs the build wrote (#825)', () => {
    const fetched: string[] = [];

    beforeEach(() => {
      fetched.length = 0;
      setCultureCatalogLoader();
      vi.stubGlobal(
        'fetch',
        vi.fn(async (url: string) => {
          fetched.push(url);
          return new Response(JSON.stringify({ 'Strings/Hero.Title': url }), { status: 200 });
        }),
      );
    });

    afterEach(() => {
      vi.unstubAllGlobals();
      setCultureCatalogLoader(async () => null);
    });

    it('asks for neutral alone when the language has no catalog of its own', async () => {
      installCulture('pt-AO', 'pt-AO', {}, null, ['neutral', 'pt-PT']);
      await setCulture('en-ZA');

      expect(fetched).toEqual(['/_equantic/strings/neutral.json']);
      expect(activeCulture().ui).toBe('en-ZA');
    });

    it('walks to the parent the build wrote, past the region it did not', async () => {
      installCulture('pt-AO', 'pt-AO', {}, null, ['neutral', 'sv']);
      await setCulture('sv-FI');

      expect(fetched).toEqual(['/_equantic/strings/sv.json']);
    });

    it("asks for a catalog by the name the build wrote, whatever the case a switcher wrote it in", async () => {
      installCulture('pt-AO', 'pt-AO', {}, null, ['neutral', 'nb-NO']);
      await setCulture('nb-no');

      expect(fetched).toEqual(['/_equantic/strings/nb-NO.json']);
    });

    it('asks for nothing when the app has no catalog at all, and keeps its strings', async () => {
      installCulture('pt-AO', 'pt-AO', { 'Strings/Hero.Title': 'kept' }, null, []);
      await setCulture('ko-KR');

      expect(fetched).toEqual([]);
      expect(str('Strings', 'Hero.Title')).toBe('kept');
    });

    it('a switch keeps the list, so the next one is held to it too', async () => {
      installCulture('pt-AO', 'pt-AO', {}, null, ['neutral']);
      await setCulture('ja-JP');
      await setCulture('th-TH');

      expect(fetched.filter((url) => !url.endsWith('neutral.json'))).toEqual([]);
    });

    it('a host with a loader of its own answers for itself', async () => {
      installCulture('pt-AO', 'pt-AO', {}, null, ['neutral']);
      const asked: string[] = [];
      setCultureCatalogLoader(async (culture) => {
        asked.push(culture);
        return culture === 'hu' ? {} : null;
      });
      await setCulture('hu-HU');

      expect(asked).toEqual(['hu-HU', 'hu']);
    });
  });

  it('a culture already in memory switches back without asking for it again', async () => {
    const asked: string[] = [];
    setCultureCatalogLoader(async (culture) => {
      asked.push(culture);
      return { 'Strings/Hero.Title': `title-${culture}` };
    });
    setCultureInvalidator(() => {});

    // Cultures unique to this test: the catalog cache is module state BY DESIGN (a switch back is
    // meant to be instant), so a shared name would make these specs order-dependent.
    installCulture('de-AT', 'de-AT', { 'Strings/Hero.Title': 'Build products' });
    await setCulture('nl');
    await setCulture('de-AT');
    await setCulture('nl');

    expect(asked).toEqual(['nl']);
    expect(str('Strings', 'Hero.Title')).toBe('title-nl');
  });

  it('the catalog PICK walks parents then neutral — the server file walk, mirrored', async () => {
    const asked: string[] = [];
    setCultureCatalogLoader(async (culture) => {
      asked.push(culture);
      return culture === 'neutral' ? { 'Strings/Hero.Title': 'Build products' } : null;
    });
    setCultureInvalidator(() => {});

    await setCulture('fr-CA');

    expect(asked).toEqual(['fr-CA', 'fr', 'neutral']);
    // The NAME still switched even though only the neutral catalog answered: formats follow
    // immediately, and the strings degrade to neutral rather than to keys.
    expect(activeCulture().ui).toBe('fr-CA');
    expect(str('Strings', 'Hero.Title')).toBe('Build products');
  });

  it('switching to the culture already in force does nothing at all', async () => {
    let renders = 0;
    setCultureInvalidator(() => renders++);
    setCultureCatalogLoader(async () => {
      throw new Error('must not fetch');
    });

    installCulture('pt-BR', 'pt-BR', {});
    await setCulture('pt-BR');

    expect(renders).toBe(0);
  });

  it('the PAIR can differ — pt-BR strings over en-US formats (D13)', async () => {
    setCultureCatalogLoader(async () => ({}));
    setCultureInvalidator(() => {});

    await setCulture('pt-BR', 'en-US');

    expect(activeCulture()).toEqual({ ui: 'pt-BR', format: 'en-US' });
  });

  it('installing a culture moves the DOCUMENT language with it', () => {
    // `<html lang>` is where a screen reader takes its pronunciation from, and nothing else. The
    // server stamps it on the page it renders; a switch with no reload used to leave it behind, so
    // the page said `lang="en"` while every word in it was Portuguese and the reader heard
    // Portuguese through English phonemes. It is also what a browser's translation offer and the
    // hyphenation dictionary read.
    document.documentElement.lang = 'en';
    installCulture('pt-BR', 'pt-BR', {});
    expect(document.documentElement.lang).toBe('pt-BR');

    installCulture('es', 'es', {});
    expect(document.documentElement.lang).toBe('es');
  });

  it('leaves the document language alone when the culture has no name', () => {
    // The neutral install (no culture at all) must not blank the attribute — an empty `lang` is
    // worse than a stale one: it tells the reader "language unknown" and it guesses.
    document.documentElement.lang = 'pt-BR';
    installCulture('', '', {});
    expect(document.documentElement.lang).toBe('pt-BR');
  });

  it('installing a new culture swaps the catalog and re-arms the warnings', async () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    setCultureCatalogLoader(async () => ({}));
    try {
      installCulture('en', 'en', {});
      str('Strings', 'Greeting');
      await new Promise((resolve) => setTimeout(resolve, 0));
      str('Strings', 'Greeting');
      installCulture('pt-BR', 'pt-BR', { 'Strings/Greeting': 'Olá, {0}!' });
      expect(str('Strings', 'Greeting')).toBe('Olá, {0}!');
      expect(warn).toHaveBeenCalledTimes(1);
    } finally {
      warn.mockRestore();
      setCultureCatalogLoader();
    }
  });
});

/** A format culture's data as the server writes it, as far as these specs read it. */
function formatOf(decimal: string, shortDatePattern: string): CultureFormat {
  return {
    ...INVARIANT_FORMAT,
    numberFormat: { ...INVARIANT_FORMAT.numberFormat, numberDecimalSeparator: decimal },
    dateTimeFormat: { ...INVARIANT_FORMAT.dateTimeFormat, shortDatePattern },
  };
}

/** #471: the FORMAT culture travels always, its strings only when there are some. */
describe('the format culture', () => {
  beforeEach(() => {
    installCulture('', '', {});
    setCultureCatalogLoader(async () => null);
    setCultureFormatLoader(async () => null);
    setCultureInvalidator(() => {});
  });

  it('is the invariant culture on a page nothing installed a culture on', () => {
    expect(formatLocale()).toBeUndefined();
    expect(activeFormatData()).toBe(INVARIANT_FORMAT);
    expect(activeFormatData()?.dateTimeFormat.shortDatePattern).toBe('MM/dd/yyyy');
  });

  it('installs the data the server wrote for it, catalog or not', () => {
    const ptBr = formatOf(',', 'dd/MM/yyyy');
    installCulture('pt-BR', 'pt-BR', {}, ptBr);
    expect(activeFormatData()).toBe(ptBr);
    expect(activeFormatData()?.dateTimeFormat.shortDatePattern).toBe('dd/MM/yyyy');
  });

  it('has no data for a culture installed without it, which the formatter reads through Intl', () => {
    installCulture('fr-FR', 'fr-FR', {});
    expect(activeFormatData()).toBeNull();
  });

  it('a switch fetches the FORMAT culture’s data beside the catalog', async () => {
    const asked: string[] = [];
    const deDe = formatOf(',', 'dd.MM.yyyy');
    setCultureFormatLoader(async (culture) => {
      asked.push(culture);
      return culture === 'de-CH' ? { format: deDe } : null;
    });

    // English strings over Swiss formats: the data installed is the FORMAT half's, and the UI half's
    // document is asked for once, for the direction its text runs in (#1568).
    await setCulture('en-GB', 'de-CH');

    expect(asked).toEqual(['de-CH', 'en-GB']);
    expect(activeFormatData()).toBe(deDe);
  });

  it('a format culture already in memory switches back without asking for it again', async () => {
    const asked: string[] = [];
    setCultureFormatLoader(async (culture) => {
      asked.push(culture);
      return { format: formatOf(culture === 'nl-BE' ? ',' : '.', 'd/MM/yyyy') };
    });

    await setCulture('nl-BE');
    await setCulture('en-IE');
    await setCulture('nl-BE');

    expect(asked).toEqual(['nl-BE', 'en-IE']);
    expect(activeFormatData()?.numberFormat.numberDecimalSeparator).toBe(',');
  });

  it('a switch with no server to answer still switches, and formats through Intl', async () => {
    await setCulture('it-IT');
    expect(activeCulture()).toEqual({ ui: 'it-IT', format: 'it-IT' });
    expect(activeFormatData()).toBeNull();
  });

  it('asks the server for the culture by its name', async () => {
    const urls: string[] = [];
    const original = globalThis.fetch;
    globalThis.fetch = (async (url: string) => {
      urls.push(url);
      return new Response(JSON.stringify({ format: formatOf(',', 'dd/MM/yyyy') }), { status: 200 });
    }) as typeof fetch;
    try {
      // The module's own transport, as boot leaves it.
      setCultureFormatLoader();
      await setCulture('pt-PT');
    } finally {
      globalThis.fetch = original;
    }
    expect(urls).toContain('/_equantic/culture/pt-PT.json');
    expect(activeFormatData()?.dateTimeFormat.shortDatePattern).toBe('dd/MM/yyyy');
  });
});
