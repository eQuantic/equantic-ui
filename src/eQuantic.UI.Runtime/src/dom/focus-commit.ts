/**
 * The moment after a pass is written, for the focus manager's driver (#1897): the pass's end (`shared/element-roots.ts`)
 * queues `commitFocus` beside the modal traps' reconciliation (#1829), and the driver fills it once it is installed.
 *
 * A registry, because the pass's end is reached from the component base, and the driver runs the transpiled
 * `FocusManager`, which reaches the runtime's export barrel: imported from there, the barrel would load every component
 * class while the base they extend is still being evaluated. The heavy module fills the light one instead.
 */

let commit: (() => void) | null = null;

/** The driver's commit, or null to stop it (its test seam). */
export function setFocusCommit(task: (() => void) | null): void {
  commit = task;
}

/** Runs the driver's commit, when a driver is installed. Queued with `afterWrite`, so twice in a pass runs once. */
export function commitFocus(): void {
  commit?.();
}
