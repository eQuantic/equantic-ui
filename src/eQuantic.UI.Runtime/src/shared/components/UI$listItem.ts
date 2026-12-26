import { ListTheme, VisualNode } from "../runtime-exports";
import { ListItem } from "./ListItem";

export function UI$listItem(title: VisualNode, subtitle: VisualNode | null = null, onPressed: (() => void) | null = null, style: ListTheme | null = null, leading: VisualNode | null = null, trailing: VisualNode | null = null, leadingWidth: number = 24, subtitleLines: number = 1, selected: boolean = false, disabled: boolean = false, key: string | null = null) {
    return new ListItem(title, subtitle, onPressed, style, leading, trailing, leadingWidth, subtitleLines, selected, disabled, { key: key });
}

