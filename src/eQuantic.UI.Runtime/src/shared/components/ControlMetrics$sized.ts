import { $SizeVariantValue, BuildContext, PartStyle, SegmentedTheme } from "../runtime-exports";
import { ControlMetrics$content } from "./ControlMetrics$content";
import { ControlMetrics$laid } from "./ControlMetrics$laid";

export function ControlMetrics$sized(context: BuildContext, size: $SizeVariantValue, part: PartStyle | null, style: SegmentedTheme | null) {
    let wide = ControlMetrics$laid(context, size, context.theme.controls, null);
    let family = ControlMetrics$laid(context, size, (style?.controls ?? null), ControlMetrics$laid(context, size, (context.theme.segmented?.controls ?? null), null));
    return PartStyle.merge(PartStyle.merge(ControlMetrics$content(wide), part), ControlMetrics$content(family)) ?? new PartStyle();
}

