import { $SizeVariantValue, BuildContext, ControlsTheme, PartStyle } from "../runtime-exports";
import { ControlMetrics$laid } from "./ControlMetrics$laid";

export function ControlMetrics$container(context: BuildContext, size: $SizeVariantValue, slot: ControlsTheme | null = null, own: ControlsTheme | null = null) {
    let look = ControlMetrics$laid(context, size, context.theme.controls, null);
    look = ControlMetrics$laid(context, size, slot, look);
    return ControlMetrics$laid(context, size, own, look) ?? new PartStyle();
}

