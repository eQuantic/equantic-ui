import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { expect, test } from '@playwright/test';

// Firefox too: eqicon states a size per format, and each engine reads a file's header its own way (#682).

/**
 * The build reads each picture's size from its header (#682). These are the fixtures its reader is held to, asked of the
 * browser: `sizes.json` is what `ImageCatalogTests` expects of the reader, so the list and a browser cannot disagree.
 */
const folder = join(__dirname, '../../eQuantic.UI.Native.Engine.Tests/Fixtures/Pictures');
type Size = { width: number; height: number; shapeOnly?: boolean };
const sizes: Record<string, Size> = JSON.parse(readFileSync(join(folder, 'sizes.json'), 'utf8'));
const types: Record<string, string> = {
  png: 'image/png',
  jpg: 'image/jpeg',
  gif: 'image/gif',
  webp: 'image/webp',
  avif: 'image/avif',
  svg: 'image/svg+xml',
};

test('each picture states the size the browser shows it at', async ({ page }) => {
  for (const [file, stated] of Object.entries(sizes)) {
    const type = types[file.slice(file.lastIndexOf('.') + 1)];
    const source = `data:${type};base64,${readFileSync(join(folder, file)).toString('base64')}`;
    const natural = await page.evaluate(async (src) => {
      const image = new Image();
      image.src = src;
      await image.decode();
      return { width: image.naturalWidth, height: image.naturalHeight };
    }, source);

    // A viewBox alone states a shape and no size: a browser fits it into 300 by 150, each engine its own way, so what
    // the member holds of the browser's answer is the aspect, within its rounding to whole pixels.
    if (stated.shapeOnly) expect(natural.width / natural.height, file).toBeCloseTo(stated.width / stated.height, 2);
    else expect(natural, file).toEqual({ width: stated.width, height: stated.height });
  }
});
