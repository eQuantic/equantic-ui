import { MenuTheme, VisualNode } from "../runtime-exports";
import { ContextMenu } from "./ContextMenu";
import { MenuItem } from "./MenuItem";

export function UI$contextMenu(child: VisualNode, items: MenuItem[], onSelect: ((int: number) => void) | null = null, style: MenuTheme | null = null, itemBuilder: ((value: number) => VisualNode) | null = null, enabled: boolean = true, key: string | null = null) {
    return new ContextMenu(child, items, onSelect, style, itemBuilder, { enabled: enabled, key: key });
}

