/**
 * The browser's answer to the reduced-motion query, as a spec stands in for it (#499): `matchMedia` answers
 * one list for that query, which counts how often it was asked and reports a new answer through its `change`
 * event, as a browser's `MediaQueryList` does when the person changes the setting. Any other query matches
 * nothing. Only specs import it.
 */
import { forgetReducedMotion, REDUCED_MOTION_QUERY as QUERY, settleReducedMotion } from './reduced-motion';

export class StubbedMotionQuery {
  /** How many times the page asked `matchMedia` for the reduced-motion query. */
  asked = 0;
  private answer: boolean;
  private readonly list: EventTarget & { readonly matches: boolean; readonly media: string };

  constructor(answer: boolean) {
    this.answer = answer;
    const target = new EventTarget();
    const read = () => this.answer;
    Object.defineProperties(target, {
      matches: { get: read },
      media: { value: QUERY },
    });
    this.list = target as EventTarget & { readonly matches: boolean; readonly media: string };
  }

  /** What `matchMedia` answers. */
  readonly matchMedia = (query: string): MediaQueryList => {
    if (query !== QUERY) {
      const other = new EventTarget();
      Object.defineProperties(other, { matches: { value: false }, media: { value: query } });
      return other as unknown as MediaQueryList;
    }
    this.asked++;
    return this.list as unknown as MediaQueryList;
  };

  /** The person changes the setting: the list reports the new answer, as the browser does. */
  report(answer: boolean): void {
    this.answer = answer;
    const event = new Event('change') as Event & { matches: boolean; media: string };
    Object.defineProperties(event, { matches: { value: answer }, media: { value: QUERY } });
    this.list.dispatchEvent(event);
  }
}

/** A fresh runtime under a browser that answers `answer`, the page not settled yet. */
export function browserAnswering(answer: boolean): StubbedMotionQuery {
  forgetReducedMotion();
  const query = new StubbedMotionQuery(answer);
  window.matchMedia = query.matchMedia;
  return query;
}

/** A fresh runtime under a browser that answers `answer`, with its page settled: the frame answers the browser. */
export function settledUnder(answer: boolean, render: () => void = () => {}): StubbedMotionQuery {
  const query = browserAnswering(answer);
  settleReducedMotion(render);
  return query;
}
