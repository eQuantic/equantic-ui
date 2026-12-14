import { $SizeVariantValue, BuildContext, ControlsTheme, Sizing } from "../runtime-exports";
import { ControlMetrics$rungAt } from "./ControlMetrics$rungAt";

export function ControlMetrics$height(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null) {
    return ControlMetrics$rungAt((family?.height ?? null), size, context.density) ?? (ControlMetrics$rungAt((context.theme.controls?.height ?? null), size, context.density) ?? Sizing.height(size, context.density));
}

