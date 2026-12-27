import { PartStyle } from "../runtime-exports";

export function ControlMetrics$content(look: PartStyle | null) {
    return look == null ? null : new PartStyle({ role: look.role, type: look.type, iconSize: look.iconSize });
}

