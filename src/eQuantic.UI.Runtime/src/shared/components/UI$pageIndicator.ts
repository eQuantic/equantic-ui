import { NavigationTheme } from "../runtime-exports";
import { PageIndicator } from "./PageIndicator";

export function UI$pageIndicator(count: number, currentIndex: number, onSelected: ((int: number) => void) | null = null, style: NavigationTheme | null = null) {
    return new PageIndicator(count, currentIndex, onSelected, style);
}

