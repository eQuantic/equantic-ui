import { $AnchorPlacementValue, MenuTheme, VisualNode } from "../runtime-exports";
import { Menu } from "./Menu";
import { MenuItem } from "./MenuItem";

export function UI$menu(trigger: VisualNode, items: MenuItem[], onSelect: ((int: number) => void) | null = null, style: MenuTheme | null = null, itemBuilder: ((value: number) => VisualNode) | null = null, placement: $AnchorPlacementValue = 'bottomStart', key: string | null = null) {
    return new Menu(trigger, items, onSelect, style, itemBuilder, { placement: placement, key: key });
}

