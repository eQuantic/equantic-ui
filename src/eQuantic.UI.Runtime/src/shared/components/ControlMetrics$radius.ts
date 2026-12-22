import { $SizeVariantValue, BuildContext, ControlsTheme, Sizing } from "../runtime-exports";
import { ControlMetrics$rung } from "./ControlMetrics$rung";

export function ControlMetrics$radius(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null, byDefault: number | null = null) {
    return ControlMetrics$rung((family?.radius ?? null), size) ?? (ControlMetrics$rung((context.theme.controls?.radius ?? null), size) ?? (byDefault ?? Sizing.radius(size)));
}

