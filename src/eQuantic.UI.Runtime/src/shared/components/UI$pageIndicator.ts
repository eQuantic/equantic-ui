import { $VariantValue, NavigationTheme } from "../runtime-exports";
import { PageIndicator } from "./PageIndicator";

export function UI$pageIndicator(count: number, currentIndex: number, onSelected: ((int: number) => void) | null = null, style: NavigationTheme | null = null, variant: $VariantValue = 'primary', key: string | null = null) {
    return new PageIndicator(count, currentIndex, onSelected, style, variant, { key: key });
}

