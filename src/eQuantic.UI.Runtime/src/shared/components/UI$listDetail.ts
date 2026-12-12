import { ListTheme, VisualNode } from "../runtime-exports";
import { ListDetail } from "./ListDetail";

export function UI$listDetail(list: () => VisualNode, detail: (() => VisualNode) | null = null, listTitle: (() => VisualNode) | null = null, title: (() => VisualNode) | null = null, onBack: (() => void) | null = null, style: ListTheme | null = null) {
    return new ListDetail(list, detail, listTitle, title, onBack, style);
}

