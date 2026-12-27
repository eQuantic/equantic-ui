import { $SizeVariantValue, BuildContext, ControlsTheme, Sizing } from "../runtime-exports";

export function ControlMetrics$gap(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null, floor: ControlsTheme | null = null) {
    return family?.gap?.of(size) ?? (context.theme.controls?.gap?.of(size) ?? (floor?.gap?.of(size) ?? Sizing.gap(size)));
}

