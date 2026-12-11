import { $SizeVariantValue, BuildContext, ControlMetrics$rung, ControlsTheme, Sizing } from "../runtime-exports";

export function ControlMetrics$gap(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null) {
    return ControlMetrics$rung((family?.gap ?? null), size) ?? (ControlMetrics$rung((context.theme.controls?.gap ?? null), size) ?? Sizing.gap(size));
}

