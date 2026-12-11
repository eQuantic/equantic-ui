import { $AnchorPlacementValue, Menu, MenuItem, MenuTheme, VisualNode } from "../runtime-exports";

export function UI$menu(trigger: VisualNode, items: MenuItem[], onSelect: ((int: number) => void) | null = null, style: MenuTheme | null = null, itemBuilder: ((value: number) => VisualNode) | null = null, placement: $AnchorPlacementValue = 'bottomStart') {
    return new Menu(trigger, items, onSelect, style, itemBuilder, { placement: placement });
}

