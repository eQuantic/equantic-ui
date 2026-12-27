import { $SizeVariantValue, BuildContext, ControlsTheme, Sizing } from "../runtime-exports";
import { ControlMetrics$spaceAt } from "./ControlMetrics$spaceAt";

export function ControlMetrics$paddingX(context: BuildContext, size: $SizeVariantValue, family: ControlsTheme | null = null) {
    return ControlMetrics$spaceAt((family?.paddingX ?? null), size, context.density) ?? (ControlMetrics$spaceAt((context.theme.controls?.paddingX ?? null), size, context.density) ?? Sizing.paddingX(size, context.density));
}

