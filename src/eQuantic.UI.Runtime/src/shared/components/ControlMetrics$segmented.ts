import { $SizeVariantValue, BuildContext, PartStyle, SegmentedTheme } from "../runtime-exports";
import { ControlMetrics$container } from "./ControlMetrics$container";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$height } from "./ControlMetrics$height";

export function ControlMetrics$segmented(context: BuildContext, size: $SizeVariantValue | null, style: SegmentedTheme | null): [SegmentedTheme, $SizeVariantValue, number, PartStyle] {
    let family = context.theme.segmented;
    let own = SegmentedTheme.default;
    let slot = SegmentedTheme.merge(SegmentedTheme.merge((family === own) ? null : own, family), style)!;
    let ladder = slot.controls;
    let drawn: $SizeVariantValue = size ?? ControlMetrics$defaultSize(context, 'medium', ladder);
    return [slot, drawn, ControlMetrics$height(context, drawn, ladder), ControlMetrics$container(context, drawn, (family?.controls ?? null), (style?.controls ?? null))];
}

