/**
 * The framed page's side of the channel (#2078): `IFrameHost` on the web. The origins it talks to come
 * from the page's configuration alone, it hears the parent window alone, and outside a frame it does
 * nothing at all.
 */

import { afterEach, describe, expect, it, vi } from 'vitest';
import { WebFrameHost } from './frame-host';
import { writeFrameEnvelope } from '../frame-envelope';
import { FrameMessage } from '../value-types';

const EDITOR = 'https://editor.example';

/** The page that frames this one: what a post goes to, and what a message comes from. */
function frameBy(): Window & { postMessage: ReturnType<typeof vi.fn> } {
  const parent = { postMessage: vi.fn() } as unknown as Window & { postMessage: ReturnType<typeof vi.fn> };
  Object.defineProperty(window, 'parent', { value: parent, configurable: true });
  return parent;
}

function message(source: unknown, origin: string, data: unknown): MessageEvent {
  return new MessageEvent('message', { data, origin, source: source as MessageEventSource });
}

describe('IFrameHost on the web', () => {
  afterEach(() => {
    Object.defineProperty(window, 'parent', { value: window, configurable: true });
    delete window.__EQ_CONFIG;
  });

  describe('outside a frame', () => {
    it('says so, posts nothing and hears nothing', () => {
      const post = vi.spyOn(window, 'postMessage');
      const host = new WebFrameHost(() => [EDITOR]);
      const heard: unknown[] = [];

      expect(host.isFramed).toBe(false);
      host.post('select', 'text:Home_Title');
      const subscription = host.subscribe((m) => heard.push(m));
      window.dispatchEvent(message(window, EDITOR, writeFrameEnvelope('refresh', '')));
      subscription.dispose();

      expect(post).not.toHaveBeenCalled();
      expect(heard).toEqual([]);
      post.mockRestore();
    });
  });

  describe('inside a frame', () => {
    it('posts to each allowed origin by name, so the browser delivers it to that one alone', () => {
      const parent = frameBy();
      const host = new WebFrameHost(() => [EDITOR, 'http://localhost:5001']);

      expect(host.isFramed).toBe(true);
      host.post('select', 'text:Home_Title');

      const envelope = writeFrameEnvelope('select', 'text:Home_Title');
      expect(parent.postMessage.mock.calls).toEqual([
        [envelope, EDITOR],
        [envelope, 'http://localhost:5001'],
      ]);
    });

    it('posts nothing when the app allowed no origin, never to any page that happens to frame it', () => {
      const parent = frameBy();

      new WebFrameHost(() => []).post('select', 'x');

      expect(parent.postMessage).not.toHaveBeenCalled();
    });

    it('hears the framing page from an allowed origin, with the origin the browser stamped', () => {
      const parent = frameBy();
      const heard: FrameMessage[] = [];
      new WebFrameHost(() => [EDITOR]).subscribe((m) => heard.push(m));

      window.dispatchEvent(message(parent, EDITOR, writeFrameEnvelope('refresh', 'text:Home_Title')));

      expect(heard).toEqual([new FrameMessage('refresh', 'text:Home_Title', EDITOR)]);
      expect(heard[0]).toBeInstanceOf(FrameMessage);
    });

    it('drops a message from another origin, from another window, and one that is not the channel’s', () => {
      const parent = frameBy();
      const heard: unknown[] = [];
      new WebFrameHost(() => [EDITOR]).subscribe((m) => heard.push(m));

      window.dispatchEvent(message(parent, 'https://elsewhere.example', writeFrameEnvelope('refresh', '')));
      window.dispatchEvent(message(window, EDITOR, writeFrameEnvelope('refresh', '')));
      window.dispatchEvent(message({}, EDITOR, writeFrameEnvelope('refresh', '')));
      window.dispatchEvent(message(parent, EDITOR, { kind: 'refresh', data: '' }));

      expect(heard).toEqual([]);
    });

    it('stops hearing once disposed, and disposing twice is fine', () => {
      const parent = frameBy();
      const heard: unknown[] = [];
      const subscription = new WebFrameHost(() => [EDITOR]).subscribe((m) => heard.push(m));

      subscription.dispose();
      subscription.dispose();
      window.dispatchEvent(message(parent, EDITOR, writeFrameEnvelope('refresh', '')));

      expect(heard).toEqual([]);
    });

    it("reads the allowed origins from the page's configuration, which the server writes", () => {
      const parent = frameBy();
      window.__EQ_CONFIG = { frameHosts: [EDITOR] };
      const heard: unknown[] = [];
      const host = new WebFrameHost();
      host.subscribe((m) => heard.push(m));

      host.post('select', 'x');
      window.dispatchEvent(message(parent, EDITOR, writeFrameEnvelope('refresh', '')));

      expect(parent.postMessage).toHaveBeenCalledWith(writeFrameEnvelope('select', 'x'), EDITOR);
      expect(heard).toHaveLength(1);
    });

    it('allows nothing when the configuration names no origin', () => {
      const parent = frameBy();
      window.__EQ_CONFIG = {};
      const heard: unknown[] = [];
      const host = new WebFrameHost();
      host.subscribe((m) => heard.push(m));

      host.post('select', 'x');
      window.dispatchEvent(message(parent, EDITOR, writeFrameEnvelope('refresh', '')));

      expect(parent.postMessage).not.toHaveBeenCalled();
      expect(heard).toEqual([]);
    });
  });
});
