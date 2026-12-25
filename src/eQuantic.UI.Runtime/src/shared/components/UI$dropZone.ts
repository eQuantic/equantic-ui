import { Size, VisualNode, ZoneAnnouncements, ZoneDrop } from "../runtime-exports";
import { SdkStrings } from "./SdkStrings";
import { DropZone } from "../zone-nodes";

export function UI$dropZone(child: VisualNode, id: string, onDropped: (zoneDrop: ZoneDrop) => void, announcements: ZoneAnnouncements | null = null, group: string = '', step: Size = Size.$zero(), onHovered: ((zoneDrop: ZoneDrop | null) => void) | null = null, accepts: ((value: ZoneDrop) => boolean) | null = null, describes: ((value: ZoneDrop) => string) | null = null, enabled: boolean = true, label: string = '', key: string | null = null) {
    return new DropZone(child, id, onDropped, announcements ?? SdkStrings.zones, { group: group, step: step, onHovered: onHovered, accepts: accepts, describes: describes, enabled: enabled, label: label, key: key });
}

