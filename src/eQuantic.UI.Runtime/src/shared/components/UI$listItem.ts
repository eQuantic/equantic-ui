import { ListTheme, VisualNode } from "../runtime-exports";
import { ListItem } from "./ListItem";

export function UI$listItem(title: VisualNode, subtitle: VisualNode | null = null, onPressed: (() => void) | null = null, style: ListTheme | null = null, key: string | null = null) {
    return new ListItem(title, subtitle, onPressed, style, { key: key });
}

