import { $SizeVariantValue, BuildContext, PartStyle, SegmentedTheme } from "../runtime-exports";
import { ControlMetrics$container } from "./ControlMetrics$container";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$height } from "./ControlMetrics$height";

export function ControlMetrics$segmented(context: BuildContext, size: $SizeVariantValue | null, style: SegmentedTheme | null): [SegmentedTheme | null, $SizeVariantValue, number, PartStyle] {
    let family = context.theme.segmented;
    let slot = SegmentedTheme.merge(family, style);
    let ladder = (slot?.controls ?? null);
    let drawn: $SizeVariantValue = size ?? ControlMetrics$defaultSize(context, 'medium', ladder);
    return [slot, drawn, ControlMetrics$height(context, drawn, ladder), ControlMetrics$container(context, drawn, (family?.controls ?? null), (style?.controls ?? null))];
}

