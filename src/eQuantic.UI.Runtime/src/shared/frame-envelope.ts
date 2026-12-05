/**
 * How a message between a page and the page it frames travels (#2078): one JSON string, tagged as
 * this channel's, holding the kind and the data, both strings. Both sides write and read it here, the
 * frame's channel (`frame-channels.ts`) and the framed page's `IFrameHost` (`devices/frame-host.ts`).
 *
 * A STRING, never an object. The browser would clone any object it is handed, and then a message's
 * shape would be whatever the sender's script built, read by a page that trusted it. The C# says a
 * message is two strings (`FrameMessage`), so that is all that crosses, and anything else a page's
 * window hears (another library's messages, an extension's) is not this channel's and is ignored.
 *
 * The ORIGIN is not in it. The browser stamps the sender's origin on every message event, and that is
 * the only origin either side reads: an origin written inside a message would be the sender's claim.
 */

/** The tag every message of the channel opens with, so a foreign message is passed over unparsed. */
const CHANNEL = 'eq.frame';
const OPENING = `{"channel":"${CHANNEL}",`;

/** A message's two strings, ready to post. A null from a page that passed one reads as empty. */
export function writeFrameEnvelope(kind: string, data: string): string {
  return JSON.stringify({ channel: CHANNEL, kind: kind ?? '', data: data ?? '' });
}

/**
 * The kind and the data a posted value carries, or null when it is not one of this channel's: not a
 * string, not JSON, another tag, or a kind or a data that is not a string.
 */
export function readFrameEnvelope(raw: unknown): { kind: string; data: string } | null {
  if (typeof raw !== 'string' || !raw.startsWith(OPENING)) return null;
  let value: unknown;
  try {
    value = JSON.parse(raw);
  } catch {
    return null;
  }
  if (value === null || typeof value !== 'object') return null;
  const { channel, kind, data } = value as Record<string, unknown>;
  if (channel !== CHANNEL || typeof kind !== 'string' || typeof data !== 'string') return null;
  return { kind, data };
}

/**
 * The origin of `address` as the browser writes a message's origin (`scheme://host[:port]`), read
 * against the page's own address, or null when it names no site a message could be traced to: an
 * address that does not parse, and an opaque origin (`about:`, `data:`, `javascript:`).
 */
export function originOf(address: string, base: string): string | null {
  let url: URL;
  try {
    url = new URL(address, base);
  } catch {
    return null;
  }
  const origin = url.origin;
  return origin && origin !== 'null' ? origin : null;
}
