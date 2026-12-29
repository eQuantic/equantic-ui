/**
 * The one moment before a pass is WRITTEN, for the work that reads what the write is about to take away: the pair of
 * `after-write.ts`. Every position of the pass is built and lowered by now, what left has been told so, and the
 * document is still the one the pass before wrote.
 *
 * A module only some pages load asks for it once, when it loads (`beforeEachWrite`), so the core that ends a pass names
 * none of them, and a page that loads none pays an empty loop. A Hero's flight is the first (#1561): the box it starts
 * from is the box the page still shows.
 *
 * Whoever writes a tree calls `aboutToWrite`: the end of a pass, and an animated builder's own frame, which writes
 * with no pass.
 */

const tasks = new Set<() => void>();

/** Runs `task` before each write, for as long as the page lives. */
export function beforeEachWrite(task: () => void): void {
  tasks.add(task);
}

/** A tree is about to be written: runs every task asked for. */
export function aboutToWrite(): void {
  for (const task of tasks) task();
}
