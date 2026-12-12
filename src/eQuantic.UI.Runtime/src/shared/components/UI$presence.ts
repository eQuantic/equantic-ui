import { $PresenceMotionValue, Presence, VisualNode } from "../runtime-exports";

export function UI$presence(child: VisualNode, enter: $PresenceMotionValue = 'fade') {
    return new Presence(child, enter);
}

