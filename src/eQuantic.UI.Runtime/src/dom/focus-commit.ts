/**
 * The moment after a pass is written, for the focus manager's driver (#1897): the pass's end (`shared/element-roots.ts`)
 * queues `commitFocus` beside the modal traps' reconciliation (#1829), and the driver fills it once it is installed. And
 * the driver's installer, which the traps' reconciliation calls when a modal layer opens, since the layer's Tab walk is
 * the driver's closed-loop scope.
 *
 * A registry, because the pass's end and the lowering are reached from the component base, and the driver runs the
 * transpiled `FocusManager`, which reaches the runtime's aggregator: imported from there, the aggregator would be
 * evaluated while the modules it re-exports are still being evaluated. The heavy module fills the light one instead, and
 * the aggregator (`shared/runtime-exports.ts`) hands it the installer once the driver has loaded.
 */

let commit: (() => void) | null = null;
let installDriver: (() => void) | null = null;

/** The driver's commit, or null to stop it (its test seam). */
export function setFocusCommit(task: (() => void) | null): void {
  commit = task;
}

/** Runs the driver's commit, when a driver is installed. Queued with `afterWrite`, so twice in a pass runs once. */
export function commitFocus(): void {
  commit?.();
}

/** The driver's installer, handed over by the aggregator that loads the driver. */
export function setFocusDriverInstaller(install: (() => void) | null): void {
  installDriver = install;
}

/** Installs the driver, for a modal layer a pass wrote: its Tab walk is the driver's, whatever wrote its marker. */
export function installFocusDriver(): void {
  installDriver?.();
}
