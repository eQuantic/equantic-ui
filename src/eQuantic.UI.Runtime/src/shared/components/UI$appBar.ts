import { NavigationTheme, VisualNode } from "../runtime-exports";
import { AppBar } from "./AppBar";

export function UI$appBar(title: VisualNode, leading: VisualNode | null = null, actions: VisualNode[] | null = null, style: NavigationTheme | null = null, headingLevel: number = 1, key: string | null = null) {
    return new AppBar(title, leading, actions, style, headingLevel, { key: key });
}

