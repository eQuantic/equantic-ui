import { $DragAxisValue, SortableTheme, SortAnnouncements, SortDrop, Space, VisualNode } from "../runtime-exports";
import { SdkStrings } from "./SdkStrings";
import { Sortable } from "../sortable-nodes";

export function UI$sortable(child: VisualNode, id: string, onDropped: (sortDrop: SortDrop) => void, announcements: SortAnnouncements | null = null, style: SortableTheme | null = null, group: string = '', axis: $DragAxisValue = 'vertical', nests: boolean = false, onHovered: ((sortDrop: SortDrop | null) => void) | null = null, accepts: ((value: SortDrop) => boolean) | null = null, enabled: boolean = true, label: string = '', indent: Space = new Space(), key: string | null = null) {
    return new Sortable(child, id, onDropped, announcements ?? SdkStrings.sorting, style, { label: label, indent: indent, group: group, axis: axis, nests: nests, onHovered: onHovered, accepts: accepts, enabled: enabled, key: key });
}

