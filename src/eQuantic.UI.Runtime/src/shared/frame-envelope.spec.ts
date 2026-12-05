/**
 * The channel's envelope (#2078): two strings in a tagged JSON string, and nothing else read as one.
 */

import { describe, expect, it } from 'vitest';
import { originOf, readFrameEnvelope, writeFrameEnvelope } from './frame-envelope';

describe('frame envelope', () => {
  it('carries the kind and the data, whatever characters they hold', () => {
    const data = '{"target":"text:Home_Title","quote":"\\"","line":"\\n"}';

    expect(readFrameEnvelope(writeFrameEnvelope('select', data))).toEqual({ kind: 'select', data });
  });

  it('writes a null from a page as empty', () => {
    expect(readFrameEnvelope(writeFrameEnvelope('refresh', null as unknown as string))).toEqual({
      kind: 'refresh',
      data: '',
    });
  });

  it.each([
    ['an object, which the browser would have cloned', { channel: 'eq.frame', kind: 'select', data: 'x' }],
    ['another library’s string', 'hello'],
    ['JSON of another tag', '{"channel":"other","kind":"select","data":"x"}'],
    ['the tag over JSON that does not parse', '{"channel":"eq.frame",'],
    ['a kind that is not a string', '{"channel":"eq.frame","kind":1,"data":"x"}'],
    ['a data that is not a string', '{"channel":"eq.frame","kind":"select","data":{"x":1}}'],
    ['nothing', undefined],
  ])('reads nothing from %s', (_, raw) => {
    expect(readFrameEnvelope(raw)).toBeNull();
  });

  it.each([
    ['https://site.example/edit?ticket=1', 'https://site.example'],
    ['https://site.example:443/', 'https://site.example'],
    ['http://localhost:5200/frames/inside', 'http://localhost:5200'],
    ['/inside', 'http://app.example:8080'],
  ])('reads the origin of %s as %s', (address, origin) => {
    expect(originOf(address, 'http://app.example:8080/host')).toBe(origin);
  });

  it.each([['about:blank'], ['data:text/html,<p>hi</p>'], ['javascript:void(0)'], ['http://']])(
    'reads no origin from %s, which names no site',
    (address) => {
      expect(originOf(address, 'http://app.example:8080/host')).toBeNull();
    },
  );
});
