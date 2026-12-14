import { $LiveRegionUrgencyValue, LiveRegion, VisualNode } from "../runtime-exports";

export function UI$liveRegion(child: VisualNode, urgency: $LiveRegionUrgencyValue = 'polite', label: string = '') {
    return new LiveRegion(child, { urgency: urgency, label: label });
}

