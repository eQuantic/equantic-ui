import { ListDetail, ListTheme, VisualNode } from "../runtime-exports";

export function UI$listDetail(list: () => VisualNode, detail: (() => VisualNode) | null = null, onBack: (() => void) | null = null, style: ListTheme | null = null) {
    return new ListDetail(list, detail, onBack, style);
}

