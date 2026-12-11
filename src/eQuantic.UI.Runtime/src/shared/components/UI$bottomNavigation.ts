import { BottomNavigation, NavigationTheme, NavItem, VisualNode } from "../runtime-exports";

export function UI$bottomNavigation(items: NavItem[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, destinationBuilder: ((value: number) => VisualNode) | null = null) {
    return new BottomNavigation(items, selected, onSelect, style, destinationBuilder);
}

