import { $SizeVariantValue, BuildContext, ControlMetrics$rungAt, ControlsTheme, Sizing } from "../runtime-exports";

export function ControlMetrics$paddingX(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null) {
    return ControlMetrics$rungAt((family?.paddingX ?? null), size, context.density) ?? (ControlMetrics$rungAt((context.theme.controls?.paddingX ?? null), size, context.density) ?? Sizing.paddingX(size, context.density));
}

