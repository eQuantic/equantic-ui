import { $MainAlignValue, NavigationTheme, VisualNode } from "../runtime-exports";
import { NavigationRail } from "./NavigationRail";
import { NavItem } from "./NavItem";

export function UI$navigationRail(items: NavItem[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, destinationBuilder: ((value: number) => VisualNode) | null = null, leading: VisualNode | null = null, alignment: $MainAlignValue = 'start', key: string | null = null) {
    return new NavigationRail(items, selected, onSelect, style, destinationBuilder, leading, alignment, { key: key });
}

