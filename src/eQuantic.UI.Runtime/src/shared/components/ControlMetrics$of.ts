import { $SizeVariantValue } from "../runtime-exports";

export function ControlMetrics$of<T>(size: $SizeVariantValue, small: T | null, medium: T | null, large: T | null, extraLarge: T | null) {
    return (() => { const $s = size; if ($s === 'small') return small; if ($s === 'medium') return medium; if ($s === 'large') return large; return extraLarge; })();
}

