import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { CultureFormat } from './utils/culture';

/**
 * A named format culture's data is the file the shell links for it (#2292): a classic script that has set
 * `window.__EQ_CULTURE_FORMAT__` before the boot module runs. Boot installs it before hydration, for the culture it
 * names and no other, so the page writes its numbers and dates as the server wrote them. A FRESH boot module every time,
 * as in boot-degradation.spec.ts: boot latches and no-ops on a second call.
 */
async function freshBoot(): Promise<typeof import('./utils/culture')> {
  vi.resetModules();
  const { boot } = await import('../../eQuantic.UI.Sdk/Resources/boot');
  await boot();
  return import('./utils/culture');
}

async function aFormatWithADecimalComma(): Promise<CultureFormat> {
  const { INVARIANT_FORMAT } = await import('./utils/culture');
  return { ...INVARIANT_FORMAT, numberFormat: { ...INVARIANT_FORMAT.numberFormat, numberDecimalSeparator: ',' } };
}

const page = window as unknown as Record<string, unknown>;

describe("a named culture's format data, linked rather than written into the document", () => {
  beforeEach(() => {
    document.body.innerHTML = '<div id="app"><p>1,5</p></div>';
    page.__EQ_CONFIG = { page: 'NoSuchPage' };
    page.__EQ_DEV__ = undefined;
    page.__EQ_CULTURE_FORMAT__ = undefined;
    page.__EQ_CULTURE__ = { name: 'pt-BR', formatName: 'pt-BR', rightToLeft: false };
    vi.spyOn(console, 'error').mockImplementation(() => {});
    vi.spyOn(console, 'log').mockImplementation(() => {});
  });

  afterEach(() => {
    vi.restoreAllMocks();
    for (const name of ['__EQ_CONFIG', '__EQ_DEV__', '__EQ_CULTURE__', '__EQ_CULTURE_FORMAT__']) delete page[name];
  });

  it('is installed before hydration when it names the page\'s format culture', async () => {
    const format = await aFormatWithADecimalComma();
    page.__EQ_CULTURE_FORMAT__ = { name: 'pt-BR', format };

    const culture = await freshBoot();

    expect(culture.activeCulture().format).toBe('pt-BR');
    expect(culture.activeFormatData()).toEqual(format);
  });

  it('is never taken for another culture, and the page then formats through Intl', async () => {
    page.__EQ_CULTURE_FORMAT__ = { name: 'de-DE', format: await aFormatWithADecimalComma() };

    const culture = await freshBoot();

    expect(culture.activeCulture().format).toBe('pt-BR');
    expect(culture.activeFormatData()).toBeNull();
  });

  it('leaves a page with no file in its culture, formatting through Intl rather than with the invariant data', async () => {
    const culture = await freshBoot();

    expect(culture.activeCulture().format).toBe('pt-BR');
    expect(culture.activeFormatData()).toBeNull();
  });
});
