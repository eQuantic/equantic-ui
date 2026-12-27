/**
 * The node class of overlay, and the owner of its lowering: importing this module loads the lowering that registers under
 * the kind, and the lowering loads the focus manager's driver, which runs a modal layer's focus (#1899). A page whose code
 * never builds an overlay loads neither, and one that does has both in the graph its document preloads.
 */
import { type SingleChildNodeConfig, type VisualChild, VisualNode } from './vocabulary';
import { TransitionSpec } from './transition-spec';
import './lowering/overlay';

/** Mirror of the C# `Overlay` (Phase C): the viewport layer above the page. */
export class Overlay extends VisualNode {
  readonly nodeKind = 'overlay';
  child: VisualChild;
  /** False = non-modal layer (toasts): pointer passes through except the layer's pressables. */
  modal = true;
  /** The dialog's accessible NAME (aria-label) — a Dialog passes its title. */
  label: string | null = null;
  /** An ALERT dialog (destructive confirm) — role="alertdialog". */
  alert = false;
  /** Visibility while `motion` is set — a closed layer stays mounted and animates out. */
  open = true;
  /** Open/close motion: the layer stays mounted in both states and fades between them. */
  motion: TransitionSpec | null = null;

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2141).
  constructor(
    child: VisualChild,
    modal = true,
    label: string | null = null,
    alert = false,
    open = true,
    motion: TransitionSpec | null = null,
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.child = child;
    this.modal = modal;
    this.label = label;
    this.alert = alert;
    this.open = open;
    this.motion = motion;
    if (config) Object.assign(this, config);
  }
}
