import { $SizeVariantValue, BuildContext, ControlsTheme, Sizing } from "../runtime-exports";

export function ControlMetrics$height(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null, floor: ControlsTheme | null = null) {
    return family?.height?.of(size, context.density) ?? (context.theme.controls?.height?.of(size, context.density) ?? (floor?.height?.of(size, context.density) ?? Sizing.height(size, context.density)));
}

