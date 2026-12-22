import { NavigationTheme, VisualNode } from "../runtime-exports";
import { AppBar } from "./AppBar";

export function UI$appBar(title: VisualNode, leading: VisualNode | null = null, actions: VisualNode[] | null = null, style: NavigationTheme | null = null, key: string | null = null) {
    return new AppBar(title, leading, actions, style, { key: key });
}

