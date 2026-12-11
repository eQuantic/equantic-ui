import { $SizeVariantValue, BuildContext, ControlMetrics$rung, ControlsTheme, Sizing } from "../runtime-exports";

export function ControlMetrics$icon(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null) {
    return ControlMetrics$rung((family?.icon ?? null), size) ?? (ControlMetrics$rung((context.theme.controls?.icon ?? null), size) ?? Sizing.icon(size));
}

