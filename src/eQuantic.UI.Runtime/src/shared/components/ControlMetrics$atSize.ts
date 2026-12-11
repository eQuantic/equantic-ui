import { $SizeVariantValue, ControlMetrics$rung, SizeLadder } from "../runtime-exports";

export function ControlMetrics$atSize(ladder: SizeLadder | null, size: $SizeVariantValue) {
    return ControlMetrics$rung(ladder, size);
}

