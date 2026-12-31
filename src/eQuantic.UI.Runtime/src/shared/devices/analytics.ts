/**
 * The web realization of C# `IAnalytics` — one push into the tag manager's dataLayer.
 *
 * GATED on an installer: `UseGtm` (or any future collector) declares itself through
 * `window.__EQ_ANALYTICS__` before the runtime boots. Without it, track() is a silent no-op —
 * filling an array nobody will ever drain is not analytics, it is a leak with a respectable name.
 *
 * With it, the push goes into the dataLayer ARRAY, which is the tag manager's own queue: pushes
 * that land before the container script finishes loading are replayed by the container itself.
 * That is why this file needs no buffer, no readiness flag and no retry — the protocol already
 * has all three.
 */

import { adoptMember } from '../../utils/adopt-member';
import { Dictionary } from '../../utils/dictionary';
import { heldIn } from '../../utils/marks';

/** What an installer (UseGtm) declares before boot. */
interface AnalyticsConfig {
  /** The dataLayer global's NAME — 'dataLayer' unless the installer renamed it. */
  dataLayer?: string;
}

declare global {
  interface Window {
    __EQ_ANALYTICS__?: AnalyticsConfig;
  }
}

/**
 * A value as a script of the page's reads it: a member, a float and a char out of their boxes (#3169), in a list, a dictionary and an
 * object of the data's own too, and a dictionary as the object its keys name. What is none of those is handed on as it is.
 */
function asTheScriptReads(value: unknown): unknown {
  const held = heldIn(value);
  if (Array.isArray(held)) return held.map(asTheScriptReads);
  if (typeof held !== 'object' || held === null) return held;
  if (held instanceof Map || held instanceof Dictionary) return entriesInto({}, held as Iterable<readonly [unknown, unknown]>);
  return Object.getPrototypeOf(held) === Object.prototype ? entriesInto({}, Object.entries(held)) : held;
}

/**
 * Each entry DEFINED on the object, not assigned: a key the data holds may be "__proto__", which an assignment (and Object.assign)
 * sends to the prototype's setter, dropping the field.
 */
function entriesInto(into: Record<string, unknown>, entries: Iterable<readonly [unknown, unknown]>): Record<string, unknown> {
  for (const [key, value] of entries) adoptMember(into, String(heldIn(key)), asTheScriptReads(value));
  return into;
}

export class WebAnalytics {
  /**
   * The C# `Track(eventName, data)` twin. `data` arrives as the runtime's `Dictionary` from
   * transpiled C#, or as a Map or a plain object from hand-written code, and flattens into the event
   * entry, the dataLayer's own shape.
   */
  track(
    eventName: string,
    data?: Dictionary<string, unknown> | Map<string, unknown> | Record<string, unknown> | null,
  ): void {
    if (typeof window === 'undefined') return;
    const config = window.__EQ_ANALYTICS__;
    if (!config) return;

    const name = config.dataLayer || 'dataLayer';
    const w = window as unknown as Record<string, unknown[]>;
    w[name] = w[name] || [];

    const entries = data instanceof Map || data instanceof Dictionary ? data : Object.entries(data ?? {});
    w[name].push(entriesInto({ event: eventName }, entries));
  }
}
