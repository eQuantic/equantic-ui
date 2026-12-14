/**
 * The moment after a pass is written, for the focus manager's driver (#1897): the pass's end (`shared/element-roots.ts`)
 * queues `commitFocus` beside the modal traps' reconciliation (#1829), and the driver fills it once it is installed. And
 * the driver's installer, which the traps' reconciliation calls when a modal layer opens, since the layer's Tab walk is
 * the driver's closed-loop scope.
 *
 * A registry, because the pass's end and the lowering are reached from the component base, and the driver runs the
 * transpiled `FocusManager`, which reaches the runtime's aggregator: imported from here, the aggregator would be
 * evaluated while the modules it re-exports are still being evaluated. The heavy module fills the light one when it
 * loads instead.
 *
 * And the driver is not the core's: the walk, the twins it runs and their records are a module a page downloads only
 * when it needs them. A page that builds a `Focus` or a `FocusScope` reaches them through its node's lowering, which
 * imports the driver, so they are in the graph the document preloads. A modal layer can come from markup no lowering
 * of ours wrote, so the first one that opens asks for the driver here, and until it has arrived the trap's own
 * `focusin` guard keeps the focus inside the layer. A page with neither never loads it, and its Tab is the browser's.
 */

let commit: (() => void) | null = null;
let installDriver: (() => void) | null = null;
/** The driver's module on its way, once a modal layer asked for it before anything had loaded it. */
let loading: Promise<void> | null = null;

/** The driver's commit, or null to stop it (its test seam). */
export function setFocusCommit(task: (() => void) | null): void {
  commit = task;
}

/** Runs the driver's commit, when a driver is installed. Queued with `afterWrite`, so twice in a pass runs once. */
export function commitFocus(): void {
  commit?.();
}

/** The driver's installer, handed over by the driver's module when it loads. */
export function setFocusDriverInstaller(install: (() => void) | null): void {
  installDriver = install;
}

/**
 * Installs the driver, for a modal layer a pass wrote: its Tab walk is the driver's, whatever wrote its marker. When the
 * driver's module has not loaded yet, it is asked for once, and installed when it arrives; a load that fails is asked
 * for again by the next layer that opens.
 */
export function installFocusDriver(): void {
  if (installDriver) {
    installDriver();
    return;
  }
  loading ??= import('./focus-manager').then(
    (driver) => driver.installFocusManager(),
    () => {
      loading = null;
    },
  );
}

/** The driver's module on its way, or null when nothing asked for it here (a test waits on it). */
export function focusDriverLoading(): Promise<void> | null {
  return loading;
}
