import { TransitionSpec, VisualNode } from "../runtime-exports";
import { Overlay } from "../overlay-nodes";

export function UI$overlay(child: VisualNode, modal: boolean = true, label: string | null = null, alert: boolean = false, open: boolean = true, motion: TransitionSpec | null = null, key: string | null = null) {
    return new Overlay(child, modal, label, alert, open, motion, { key: key });
}

