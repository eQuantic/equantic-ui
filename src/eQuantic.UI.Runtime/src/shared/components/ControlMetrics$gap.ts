import { $SizeVariantValue, BuildContext, ControlsTheme, Sizing } from "../runtime-exports";
import { ControlMetrics$spaceOf } from "./ControlMetrics$spaceOf";

export function ControlMetrics$gap(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null) {
    return ControlMetrics$spaceOf((family?.gap ?? null), size) ?? (ControlMetrics$spaceOf((context.theme.controls?.gap ?? null), size) ?? Sizing.gap(size));
}

