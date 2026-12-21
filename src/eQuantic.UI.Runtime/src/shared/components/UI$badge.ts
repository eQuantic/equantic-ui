import { $VariantValue, BadgeTheme } from "../runtime-exports";
import { Badge } from "./Badge";

export function UI$badge(count: number = 0, max: number = 99, variant: $VariantValue = 'destructive', style: BadgeTheme | null = null, neutral: boolean = false, dot: boolean = false, ring: boolean = false, key: string | null = null) {
    return new Badge(count, max, variant, style, neutral, dot, ring, { key: key });
}

