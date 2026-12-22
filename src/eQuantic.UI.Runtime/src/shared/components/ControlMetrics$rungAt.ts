import { $DensityValue, $SizeVariantValue, DensityLadder } from "../runtime-exports";
import { ControlMetrics$rung } from "./ControlMetrics$rung";

export function ControlMetrics$rungAt(ladder: DensityLadder | null, size: $SizeVariantValue, density: $DensityValue) {
    return ControlMetrics$rung(density === 'compact' ? (ladder?.compact ?? null) : (ladder?.comfortable ?? null), size);
}

