import { NavigationTheme, Tabs, VisualNode } from "../runtime-exports";

export function UI$tabs(labels: string[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, tabBuilder: ((value: number) => VisualNode) | null = null) {
    return new Tabs(labels, selected, onSelect, style, tabBuilder);
}

