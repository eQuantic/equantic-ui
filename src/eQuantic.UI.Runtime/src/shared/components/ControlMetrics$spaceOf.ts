import { $SizeVariantValue, SpaceLadder } from "../runtime-exports";
import { ControlMetrics$of } from "./ControlMetrics$of";

export function ControlMetrics$spaceOf(ladder: SpaceLadder | null, size: $SizeVariantValue) {
    return ControlMetrics$of(size, (ladder?.small ?? null), (ladder?.medium ?? null), (ladder?.large ?? null), (ladder?.xLarge ?? null));
}

