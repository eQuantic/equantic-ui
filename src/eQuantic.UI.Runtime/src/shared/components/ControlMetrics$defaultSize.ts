import { $SizeVariantValue, BuildContext, ControlsTheme } from "../runtime-exports";

export function ControlMetrics$defaultSize(context: BuildContext, byDefault: $SizeVariantValue, family: ControlsTheme | null = null, floor: ControlsTheme | null = null) {
    return family?.defaultSize ?? (context.theme.controls?.defaultSize ?? (floor?.defaultSize ?? byDefault));
}

