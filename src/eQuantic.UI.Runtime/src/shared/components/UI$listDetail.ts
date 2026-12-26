import { ListTheme, VisualNode } from "../runtime-exports";
import { ListDetail } from "./ListDetail";

export function UI$listDetail(list: () => VisualNode, detail: (() => VisualNode) | null = null, onBack: (() => void) | null = null, listTitle: (() => VisualNode | null) | null = null, title: (() => VisualNode | null) | null = null, style: ListTheme | null = null, placeholder: VisualNode | null = null, listWidth: number = 360, twoPaneFrom: number = 840, headingLevel: number = 1, key: string | null = null) {
    return new ListDetail(list, detail, onBack, listTitle, title, style, placeholder, listWidth, twoPaneFrom, headingLevel, { key: key });
}

