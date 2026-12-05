import { FrameMessage } from '../value-types';
import { readFrameEnvelope, writeFrameEnvelope } from '../frame-envelope';

/**
 * The browser's realization of the C# `IFrameHost` (#2078): the page that frames this one, over
 * `postMessage` to the parent window and the `message` event.
 *
 * WHO it talks to comes from the server and nowhere else: the origins the app allowed
 * (`AllowFrameHostOrigins`, `EQuantic:FrameHost:AllowedOrigins`), which the shell writes into the
 * page's configuration as `frameHosts`. A message is heard only when it came from the parent window
 * and the browser says it came from one of them; a post is addressed to each of them by name, so the
 * browser delivers it only to a parent of that origin and drops it for any other. Nothing in a message
 * can widen either list.
 *
 * Inert where there is nobody to talk to: outside a frame it posts nothing and installs no listener,
 * and with no origin allowed it hears nothing and sends nothing.
 */
export class WebFrameHost {
  /** The origins allowed, read when asked, as the page's configuration holds them. */
  private readonly allowed: () => readonly string[];

  constructor(allowed: () => readonly string[] = configuredHosts) {
    this.allowed = allowed;
  }

  /** Whether this page is shown in a frame of another page. */
  get isFramed(): boolean {
    if (typeof window === 'undefined') return false;
    try {
      return window.parent !== window;
    } catch {
      // A browser that refuses to compare the two windows has put a frame between them.
      return true;
    }
  }

  /** Posts to the framing page, when its origin is one the app allows: to each by name, so no other hears it. */
  post(kind: string, data: string): void {
    if (!this.isFramed) return;
    const allowed = this.allowed();
    if (allowed.length === 0) return;
    const message = writeFrameEnvelope(kind, data);
    for (const origin of allowed) window.parent.postMessage(message, origin);
  }

  /** What the framing page posts, from an allowed origin. Disposing twice is fine. */
  subscribe(onMessage: (message: FrameMessage) => void): { dispose(): void } {
    if (!this.isFramed) return { dispose(): void {} };
    const hear = (event: MessageEvent): void => {
      if (event.source === null || event.source !== window.parent) return;
      if (!this.allowed().includes(event.origin)) return;
      const envelope = readFrameEnvelope(event.data);
      if (envelope) onMessage(new FrameMessage(envelope.kind, envelope.data, event.origin));
    };
    window.addEventListener('message', hear);
    let listening = true;
    return {
      dispose(): void {
        if (!listening) return;
        listening = false;
        window.removeEventListener('message', hear);
      },
    };
  }
}

/** The origins the server wrote into the page's configuration, or none. */
function configuredHosts(): readonly string[] {
  if (typeof window === 'undefined') return [];
  const hosts = window.__EQ_CONFIG?.frameHosts;
  return Array.isArray(hosts) ? hosts.filter((host): host is string => typeof host === 'string') : [];
}
