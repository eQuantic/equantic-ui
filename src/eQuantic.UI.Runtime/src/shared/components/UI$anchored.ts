import { $AnchorPanelRoleValue, $AnchorPlacementValue, Anchored, BoxStyle, Point, Space, TransitionSpec, VisualNode } from "../runtime-exports";

export function UI$anchored(anchor: VisualNode, panel: VisualNode, placement: $AnchorPlacementValue = 'bottomStart', at: Point | null = null, gap: Space | null = null, open: boolean = false, onDismiss: (() => void) | null = null, matchAnchorWidth: boolean = false, openOnHover: boolean = false, panelRole: $AnchorPanelRoleValue = 'none', activeIndex: number = -1, describesAnchor: boolean = false, scrimStyle: BoxStyle | null = null, motion: TransitionSpec | null = null, key: string | null = null) {
    return new Anchored(anchor, panel, placement, at, gap, open, onDismiss, matchAnchorWidth, openOnHover, panelRole, activeIndex, describesAnchor, scrimStyle, motion, { key: key });
}

