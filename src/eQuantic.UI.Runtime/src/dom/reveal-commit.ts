/**
 * When a node a component asked for is brought into view (#676): after the write that follows the ask, and after what that
 * write owes, so a node the same handler added is there, a scroll view it mounted stands where it opens, and the focus has
 * moved. With no render on its way there is no write to wait for, and it goes in the turn that asked.
 *
 * What brings it (`reveal.ts`) is a module a page downloads with its first ask: a page that never asks pays for the wait
 * alone.
 */

import { whenRendersAreDone } from '../core/render-scheduler';
import { afterWrite, reportUncaught } from '../shared/after-write';
import type { BuildOwner } from '../shared/components/BuildOwner';

/** The trees with an ask nobody answered yet. */
const asking = new Set<BuildOwner>();

/** A node of `owner`'s tree is asked for. */
export function askReveals(owner: BuildOwner): void {
  if (asking.size === 0) {
    // Behind what the write owes, which is queued by then: the turn after it.
    whenRendersAreDone(() => afterWrite(() => afterWrite(answer)));
  }
  asking.add(owner);
}

function answer(): void {
  import('./reveal').then((driver) => {
    const owners = [...asking];
    asking.clear();
    for (const owner of owners) {
      for (const request of owner.takeReveals()) driver.bringIntoView(request);
    }
  }, reportUncaught);
}
