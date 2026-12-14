import { $SizeVariantValue, SizeLadder } from "../runtime-exports";
import { ControlMetrics$rung } from "./ControlMetrics$rung";

export function ControlMetrics$atSize(ladder: SizeLadder | null, size: $SizeVariantValue) {
    return ControlMetrics$rung(ladder, size);
}

