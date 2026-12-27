import { BoxStyle } from "../runtime-exports";

export function ControlMetrics$recolours(look: BoxStyle) {
    return !((look.hover?.foreground ?? null) == null) || !((look.focus?.foreground ?? null) == null) || !((look.pressed?.foreground ?? null) == null);
}

