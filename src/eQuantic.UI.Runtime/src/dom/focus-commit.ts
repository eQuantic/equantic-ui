/**
 * The moment after a pass is written, for the focus manager's driver (#1897): the pass's end (`shared/element-roots.ts`)
 * queues `commitFocus`, and the driver fills it once it is installed.
 *
 * A registry, because the pass's end and the lowering are reached from the component base, and the driver runs the
 * transpiled `FocusManager`, which reaches the runtime's aggregator: imported from here, the aggregator would be
 * evaluated while the modules it re-exports are still being evaluated. The heavy module fills the light one when it
 * loads instead.
 *
 * And the driver is not the core's: the walk, the twins it runs and their records are a module a page downloads only
 * when it needs them. A page that builds a `Focus`, a `FocusScope` or an `Overlay` reaches them through its node's
 * lowering, which imports the driver, so they are in the graph the document preloads. A modal layer can come from markup
 * no lowering of ours wrote (`[data-eq-trap]`), so the first one a pass leaves in the document asks for the driver here.
 * Where the focus goes in and out of a layer is the driver's (#1899): until it has arrived, what happens here is that the
 * element that had the focus is kept for it, and a focus that lands behind the layer is held on the layer itself.
 */

/** A modal, open layer, as the lowerings mark it. */
const LAYER = '[data-eq-trap]';

let commit: (() => void) | null = null;
let installDriver: (() => void) | null = null;
/** The driver's module on its way, once a modal layer asked for it before anything had loaded it. */
let loading: Promise<void> | null = null;
/** What had the focus when the first layer opened, and that layer, while the driver is on its way. */
let early: { opener: Element | null; layer: Element } | null = null;

/** The driver's commit, or null to stop it (its test seam). */
export function setFocusCommit(task: (() => void) | null): void {
  commit = task;
}

/**
 * Runs the driver's commit, when a driver is installed, and asks for one when the pass left a modal layer and none is.
 * Queued with `afterWrite`, so twice in a pass runs once.
 */
export function commitFocus(): void {
  if (commit === null && typeof document !== 'undefined') {
    if (document.querySelector(LAYER) !== null) awaitDriver();
    else giveBackEarly();
  }
  commit?.();
}

/** The driver's installer, handed over by the driver's module when it loads. */
export function setFocusDriverInstaller(install: (() => void) | null): void {
  installDriver = install;
}

/** What had the focus when a layer opened before the driver had loaded, handed over once; null when none did. */
export function takeEarlyOpener(): { opener: Element | null; layer: Element } | null {
  const taken = early;
  early = null;
  return taken;
}

/**
 * The layers closed before the driver arrived: what had the focus gets it back here, unless it left or the focus is on a
 * control somewhere else, and the record goes with them, so a layer that opens later does not take it for its own.
 */
function giveBackEarly(): void {
  const taken = takeEarlyOpener();
  if (taken === null || !taken.opener?.isConnected) return;
  const active = document.activeElement;
  if (active === null || active === document.body || taken.layer.contains(active)) (taken.opener as HTMLElement).focus();
}

/**
 * A layer is in the document and no driver is installed: one whose module has loaded installs now, and one that has not
 * is asked for once and installed when it arrives, when it commits what it found. A load that fails is asked for again
 * by the next pass that leaves a layer.
 */
function awaitDriver(): void {
  if (installDriver !== null) {
    installDriver();
    return;
  }
  const active = document.activeElement;
  const layer = document.querySelector(LAYER) as Element;
  const held = active !== null && active.closest(LAYER) !== null;
  // Asked again while the module is on its way, or after a load that failed, the focus may be held on the layer, or be
  // nowhere since a layer that held it was replaced by this one: what had it before is still the opener.
  const nowhere = active === null || active === document.body;
  early = { opener: held || nowhere ? (early?.opener ?? null) : active, layer };
  if (loading !== null) return;
  window.addEventListener('focusin', holdOnTheLayer, true);
  loading = import('./focus-manager').then(
    (driver) => {
      window.removeEventListener('focusin', holdOnTheLayer, true);
      driver.installFocusManager();
      commit?.();
    },
    () => {
      window.removeEventListener('focusin', holdOnTheLayer, true);
      loading = null;
    },
  );
}

/** The driver's module is on its way: nothing behind the topmost layer keeps the focus. */
function holdOnTheLayer(event: FocusEvent): void {
  const layers = document.querySelectorAll<HTMLElement>(LAYER);
  const layer = layers.length === 0 ? null : layers[layers.length - 1];
  if (layer !== null && event.target instanceof Element && !layer.contains(event.target)) layer.focus();
}

/** The driver's module on its way, or null when nothing asked for it here (a test waits on it). */
export function focusDriverLoading(): Promise<void> | null {
  return loading;
}

/** Test seam: forgets a load and what it kept. */
export function resetFocusCommit(): void {
  if (typeof window !== 'undefined') window.removeEventListener('focusin', holdOnTheLayer, true);
  loading = null;
  early = null;
}
