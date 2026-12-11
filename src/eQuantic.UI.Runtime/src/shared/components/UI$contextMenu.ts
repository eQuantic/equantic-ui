import { ContextMenu, MenuItem, MenuTheme, VisualNode } from "../runtime-exports";

export function UI$contextMenu(child: VisualNode, items: MenuItem[], onSelect: ((int: number) => void) | null = null, style: MenuTheme | null = null, itemBuilder: ((value: number) => VisualNode) | null = null, enabled: boolean = true) {
    return new ContextMenu(child, items, onSelect, style, itemBuilder, { enabled: enabled });
}

