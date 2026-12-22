import { NavigationTheme, VisualNode } from "../runtime-exports";
import { Tabs } from "./Tabs";

export function UI$tabs(labels: string[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, tabBuilder: ((value: number) => VisualNode) | null = null, key: string | null = null) {
    return new Tabs(labels, selected, onSelect, style, tabBuilder, { key: key });
}

