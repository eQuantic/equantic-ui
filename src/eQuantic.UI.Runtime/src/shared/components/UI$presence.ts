import { $PresenceMotionValue, Presence, VisualNode } from "../runtime-exports";

export function UI$presence(child: VisualNode, enter: $PresenceMotionValue = 'fade', key: string | null = null) {
    return new Presence(child, enter, { key: key });
}

