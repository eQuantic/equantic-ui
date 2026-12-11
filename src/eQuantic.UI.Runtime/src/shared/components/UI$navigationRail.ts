import { NavigationRail, NavigationTheme, NavItem, VisualNode } from "../runtime-exports";

export function UI$navigationRail(items: NavItem[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, destinationBuilder: ((value: number) => VisualNode) | null = null, leading: VisualNode | null = null) {
    return new NavigationRail(items, selected, onSelect, style, destinationBuilder, leading);
}

