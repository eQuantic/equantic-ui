import { $DensityValue, $SizeVariantValue, SpaceDensityLadder } from "../runtime-exports";
import { ControlMetrics$spaceOf } from "./ControlMetrics$spaceOf";

export function ControlMetrics$spaceAt(ladder: SpaceDensityLadder | null, size: $SizeVariantValue, density: $DensityValue) {
    return ControlMetrics$spaceOf(density === 'compact' ? (ladder?.compact ?? null) : (ladder?.comfortable ?? null), size);
}

