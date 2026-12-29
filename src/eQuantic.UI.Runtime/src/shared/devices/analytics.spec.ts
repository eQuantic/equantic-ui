/**
 * The web realization of `IAnalytics`: one push into the tag manager's dataLayer — GATED on an
 * installer having declared itself. Without `__EQ_ANALYTICS__`, track() is a silent no-op:
 * filling an array nobody drains is not analytics, it is a leak with a respectable name.
 */

import { afterEach, describe, expect, it } from 'vitest';
import { WebAnalytics } from './analytics';
import { box, CHAR } from '../../utils/box';
import { dictionary } from '../../utils/dictionary';

interface AnalyticsWindow {
  __EQ_ANALYTICS__?: { dataLayer?: string };
  dataLayer?: unknown[];
  eqData?: unknown[];
}

const w = window as unknown as AnalyticsWindow;

describe('WebAnalytics (IAnalytics realization)', () => {
  afterEach(() => {
    delete w.__EQ_ANALYTICS__;
    delete w.dataLayer;
    delete w.eqData;
  });

  it('without an installer, tracking is a silent no-op', () => {
    new WebAnalytics().track('sign_up');

    expect(w.dataLayer).toBeUndefined();
  });

  it('with an installer, the event lands in the dataLayer — created if the container has not', () => {
    w.__EQ_ANALYTICS__ = {};

    new WebAnalytics().track('sign_up');

    // The dataLayer ARRAY is the tag manager's own queue: pushes made before the container
    // loads are replayed by the container itself — which is why this file has no buffer.
    expect(w.dataLayer).toEqual([{ event: 'sign_up' }]);
  });

  it('data flattens into the entry, whether it crossed as a Map or an object', () => {
    w.__EQ_ANALYTICS__ = {};
    const analytics = new WebAnalytics();

    analytics.track('purchase', new Map<string, unknown>([['value', 42]]));
    analytics.track('refund', { value: 7 });
    analytics.track('share', dictionary<string, unknown>([['channel', 'mail']]));

    expect(w.dataLayer).toEqual([
      { event: 'purchase', value: 42 },
      { event: 'refund', value: 7 },
      { event: 'share', channel: 'mail' },
    ]);
  });

  it('hands the tag manager a char and a member as the values they are, and in no box', () => {
    w.__EQ_ANALYTICS__ = {};
    const tone = { names: ['Cool'], keys: ['cool'], values: [1], flags: false, digits: 8 };
    const analytics = new WebAnalytics();

    analytics.track('a', dictionary<string, unknown>([['grade', box('A', CHAR)]]));
    analytics.track('b', { tone: box('cool', 'Tone', tone) });

    const [first, second] = w.dataLayer as Record<string, unknown>[];
    expect(first.grade).toBe('A');
    expect(second.tone).toBe('cool');
  });

  it('hands over what a list and a dictionary of the data hold, each in no box, and a dictionary as an object', () => {
    w.__EQ_ANALYTICS__ = {};
    const day = new Date(0);
    const line = dictionary<string, unknown>([['item_id', 'x'], ['grade', box('A', CHAR)]]);

    new WebAnalytics().track('purchase', { items: [line, box('B', CHAR)], of: { grade: box('C', CHAR) }, day });

    const [sent] = w.dataLayer as Record<string, unknown>[];
    expect(sent).toEqual({ event: 'purchase', items: [{ item_id: 'x', grade: 'A' }, 'B'], of: { grade: 'C' }, day });
    expect(sent.day).toBe(day);
  });

  it('keeps a field named "__proto__" as a field, whatever shape the data crossed as', () => {
    w.__EQ_ANALYTICS__ = {};
    const analytics = new WebAnalytics();

    analytics.track('a', dictionary<string, unknown>([['__proto__', 1]]));
    analytics.track('b', JSON.parse('{"__proto__": 2}') as Record<string, unknown>);

    const [first, second] = w.dataLayer as Record<string, unknown>[];
    expect(Object.keys(first)).toEqual(['event', '__proto__']);
    expect(Object.keys(second)).toEqual(['event', '__proto__']);
    expect(Object.getPrototypeOf(first)).toBe(Object.prototype);
  });

  it('a renamed dataLayer is honoured', () => {
    w.__EQ_ANALYTICS__ = { dataLayer: 'eqData' };

    new WebAnalytics().track('sign_up');

    expect(w.eqData).toEqual([{ event: 'sign_up' }]);
    expect(w.dataLayer).toBeUndefined();
  });
});
