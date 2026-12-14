import { $SizeVariantValue, SizeLadder } from "../runtime-exports";

export function ControlMetrics$rung(ladder: SizeLadder | null, size: $SizeVariantValue) {
    return (() => { const $s = size; if ($s === 'small') return (ladder?.small ?? null); if ($s === 'medium') return (ladder?.medium ?? null); if ($s === 'large') return (ladder?.large ?? null); return (ladder?.xLarge ?? null); })();
}

