/**
 * When a node a component asked for is brought into view (#676): after the write that follows the ask, and after what that
 * write owes, so a node the same handler added is there, a scroll view it mounted stands where it opens, and the focus has
 * moved. With no render on its way there is no write to wait for.
 *
 * What brings it (`reveal.ts`) is a module a page downloads with its first ask: a page that never asks pays for the wait
 * alone. It is downloaded before the wait, so an ask made meanwhile waits for its own render too.
 */

import { renderPending, whenRendersAreDone } from '../core/render-scheduler';
import { afterWrite, reportUncaught } from '../shared/after-write';
import type { BuildOwner } from '../shared/components/BuildOwner';

type Driver = typeof import('./reveal');

/** The trees with an ask nobody answered yet. */
const asking = new Set<BuildOwner>();

/** A node of `owner`'s tree is asked for. */
export function askReveals(owner: BuildOwner): void {
  const idle = asking.size === 0;
  asking.add(owner);
  if (idle) import('./reveal').then(answerAfterTheWrite, drop);
}

function answerAfterTheWrite(driver: Driver): void {
  // Behind what the write owes, which is queued by then: the turn after it.
  whenRendersAreDone(() => afterWrite(() => afterWrite(() => answer(driver))));
}

function answer(driver: Driver): void {
  // What the write owed can have set a state and asked again.
  if (renderPending()) return answerAfterTheWrite(driver);
  driver.bringIntoView(taken());
}

/** The module did not arrive. What was asked is dropped, so nothing moves long after it, and the next ask downloads again. */
function drop(error: unknown): void {
  taken();
  reportUncaught(error);
}

/** What every tree was asked, once, in the order it was asked: a page can hold two trees, and each knows its own asks. */
function taken() {
  const owners = [...asking];
  asking.clear();
  return owners.flatMap((owner) => [...owner.takeReveals()]).sort((a, b) => a.order - b.order);
}
