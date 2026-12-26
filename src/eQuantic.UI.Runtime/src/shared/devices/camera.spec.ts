import { afterEach, describe, expect, it, vi } from 'vitest';
import { ImageData } from '../primitive-values';
import { WebCamera } from './camera';

/** What a page reads of a capture is the C# `ImageData`, its members included (#2202). */
describe('WebCamera', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
    document.body.replaceChildren();
  });

  it('captures the frame of its preview as an image a page can write as a data URI', async () => {
    const stream = { getTracks: () => [] };
    vi.stubGlobal('navigator', { mediaDevices: { getUserMedia: () => Promise.resolve(stream) } });
    const session = (await new WebCamera().startPreviewAsync())!;
    const video = document.createElement('video');
    video.dataset.eqCamera = session.id;
    Object.defineProperty(video, 'videoWidth', { value: 4 });
    Object.defineProperty(video, 'videoHeight', { value: 3 });
    document.body.append(video);
    // The browser's encoder is not in jsdom: four bytes stand for the file it writes.
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null);
    vi.spyOn(HTMLCanvasElement.prototype, 'toDataURL').mockReturnValue('data:image/png;base64,iVBORw==');

    const captured = session.capture();

    expect(captured).toBeInstanceOf(ImageData);
    expect([captured!.width, captured!.height, captured!.name]).toEqual([4, 3, null]);
    expect(captured!.toDataUri()).toBe('data:image/png;base64,iVBORw==');
  });
});
