import { $SizeVariantValue, SpaceLadder } from "../runtime-exports";

export function ControlMetrics$spaceOf(ladder: SpaceLadder | null, size: $SizeVariantValue) {
    return (() => { const $s = size; if ($s === 'small') return (ladder?.small ?? null); if ($s === 'medium') return (ladder?.medium ?? null); if ($s === 'large') return (ladder?.large ?? null); return (ladder?.xLarge ?? null); })();
}

