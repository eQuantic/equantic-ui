import { NavigationTheme, VisualNode } from "../runtime-exports";
import { BottomNavigation } from "./BottomNavigation";
import { NavItem } from "./NavItem";

export function UI$bottomNavigation(items: NavItem[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, destinationBuilder: ((value: number) => VisualNode) | null = null, key: string | null = null) {
    return new BottomNavigation(items, selected, onSelect, style, destinationBuilder, { key: key });
}

