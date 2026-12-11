import { ListItem, ListTheme, VisualNode } from "../runtime-exports";

export function UI$listItem(title: VisualNode, subtitle: VisualNode | null = null, onPressed: (() => void) | null = null, style: ListTheme | null = null) {
    return new ListItem(title, subtitle, onPressed, style);
}

