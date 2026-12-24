import { expect, type Page } from '@playwright/test';
import { inflateSync } from 'node:zlib';

export interface Picture {
  width: number;
  height: number;
  rgba: Uint8Array;
}

/** An 8-bit RGB or RGBA PNG, any scanline filter: what the goldens and the browser's captures are. */
export function decode(png: Buffer): Picture {
  let width = 0;
  let height = 0;
  let channels = 0;
  const parts: Buffer[] = [];
  for (let at = 8; at + 8 <= png.length; ) {
    const length = png.readUInt32BE(at);
    const type = png.toString('ascii', at + 4, at + 8);
    const data = png.subarray(at + 8, at + 8 + length);
    if (type === 'IHDR') {
      width = data.readUInt32BE(0);
      height = data.readUInt32BE(4);
      channels = data[9] === 6 ? 4 : data[9] === 2 ? 3 : 0;
      if (data[8] !== 8 || channels === 0 || data[12] !== 0) throw new Error(`unsupported PNG, colour type ${data[9]}`);
    } else if (type === 'IDAT') parts.push(data);
    else if (type === 'IEND') break;
    at += 12 + length;
  }
  const raw = inflateSync(Buffer.concat(parts));
  const stride = width * channels;
  const rows = new Uint8Array(stride * height);
  for (let y = 0; y < height; y++) {
    const filter = raw[y * (stride + 1)];
    for (let x = 0; x < stride; x++) {
      const value = raw[y * (stride + 1) + 1 + x];
      const left = x >= channels ? rows[y * stride + x - channels] : 0;
      const up = y > 0 ? rows[(y - 1) * stride + x] : 0;
      const corner = x >= channels && y > 0 ? rows[(y - 1) * stride + x - channels] : 0;
      let predicted = 0;
      if (filter === 1) predicted = left;
      else if (filter === 2) predicted = up;
      else if (filter === 3) predicted = (left + up) >> 1;
      else if (filter === 4) {
        const p = left + up - corner;
        const [pa, pb, pc] = [Math.abs(p - left), Math.abs(p - up), Math.abs(p - corner)];
        predicted = pa <= pb && pa <= pc ? left : pb <= pc ? up : corner;
      }
      rows[y * stride + x] = (value + predicted) & 0xff;
    }
  }
  if (channels === 4) return { width, height, rgba: rows };
  const rgba = new Uint8Array(width * height * 4);
  for (let p = 0; p < width * height; p++) {
    rgba.set([rows[p * 3], rows[p * 3 + 1], rows[p * 3 + 2], 255], p * 4);
  }
  return { width, height, rgba };
}

/** The element with this id as the browser paints it, one pixel per device pixel, sitting on whole pixels. */
export async function photograph(page: Page, scene: string): Promise<Picture> {
  const element = page.locator(`#${scene}`);
  const box = await element.boundingBox();
  expect(box, `${scene} is on the page`).not.toBeNull();
  for (const value of [box!.x, box!.y, box!.width, box!.height]) {
    expect(Number.isInteger(value), `${scene} sits on whole pixels: ${JSON.stringify(box)}`).toBe(true);
  }
  return decode(await page.screenshot({ clip: box!, scale: 'device', animations: 'disabled' }));
}
