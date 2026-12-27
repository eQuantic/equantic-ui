import { $SizeVariantValue, SizeLadder } from "../runtime-exports";
import { ControlMetrics$of } from "./ControlMetrics$of";

export function ControlMetrics$rung(ladder: SizeLadder | null, size: $SizeVariantValue) {
    return ControlMetrics$of(size, (ladder?.small ?? null), (ladder?.medium ?? null), (ladder?.large ?? null), (ladder?.xLarge ?? null));
}

