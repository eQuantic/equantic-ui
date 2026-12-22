import { ListTheme, VisualNode } from "../runtime-exports";
import { ListDetail } from "./ListDetail";

export function UI$listDetail(list: () => VisualNode, detail: (() => VisualNode) | null = null, onBack: (() => void) | null = null, listTitle: (() => VisualNode | null) | null = null, title: (() => VisualNode | null) | null = null, style: ListTheme | null = null, key: string | null = null) {
    return new ListDetail(list, detail, onBack, listTitle, title, style, { key: key });
}

