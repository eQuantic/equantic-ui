import { $SizeVariantValue, BuildContext, ControlsTheme, Sizing } from "../runtime-exports";
import { ControlMetrics$rungAt } from "./ControlMetrics$rungAt";

export function ControlMetrics$labelSize(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null) {
    return ControlMetrics$rungAt((family?.labelSize ?? null), size, context.density) ?? (ControlMetrics$rungAt((context.theme.controls?.labelSize ?? null), size, context.density) ?? Sizing.labelSize(size, context.density));
}

