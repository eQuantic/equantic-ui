import { $SizeVariantValue, BuildContext, ControlsTheme } from "../runtime-exports";

export function ControlMetrics$outlineWidth(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null, floor: ControlsTheme | null = null) {
    return family?.outlineWidth?.of(size) ?? (context.theme.controls?.outlineWidth?.of(size) ?? (floor?.outlineWidth?.of(size) ?? null));
}

