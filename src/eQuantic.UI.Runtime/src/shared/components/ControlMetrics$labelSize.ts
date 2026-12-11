import { $SizeVariantValue, BuildContext, ControlMetrics$rungAt, ControlsTheme, Sizing } from "../runtime-exports";

export function ControlMetrics$labelSize(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null) {
    return ControlMetrics$rungAt((family?.labelSize ?? null), size, context.density) ?? (ControlMetrics$rungAt((context.theme.controls?.labelSize ?? null), size, context.density) ?? Sizing.labelSize(size, context.density));
}

