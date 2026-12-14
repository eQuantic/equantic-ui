import { $DensityValue, DensityPair } from "../runtime-exports";

export function ControlMetrics$atDensity(value: DensityPair | null, density: $DensityValue) {
    return density === 'compact' ? (value?.compact ?? null) : (value?.comfortable ?? null);
}

