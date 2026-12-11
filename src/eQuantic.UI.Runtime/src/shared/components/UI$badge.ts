import { $VariantValue, Badge, BadgeTheme } from "../runtime-exports";

export function UI$badge(count: number = 0, max: number = 99, variant: $VariantValue = 'destructive', style: BadgeTheme | null = null) {
    return new Badge(count, max, variant, style);
}

