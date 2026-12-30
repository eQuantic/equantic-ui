import { $SizeVariantValue, BuildContext, ControlsTheme, Sizing } from "../runtime-exports";

export function ControlMetrics$paddingX(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null, floor: ControlsTheme | null = null) {
    return family?.paddingX?.of(size, context.density) ?? (context.theme.controls?.paddingX?.of(size, context.density) ?? (floor?.paddingX?.of(size, context.density) ?? Sizing.paddingX(size, context.density)));
}

