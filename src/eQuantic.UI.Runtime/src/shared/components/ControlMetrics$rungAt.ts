import { $DensityValue, $SizeVariantValue, ControlMetrics$rung, DensityLadder } from "../runtime-exports";

export function ControlMetrics$rungAt(ladder: DensityLadder | null, size: $SizeVariantValue, density: $DensityValue) {
    return ControlMetrics$rung(density === 'compact' ? (ladder?.compact ?? null) : (ladder?.comfortable ?? null), size);
}

