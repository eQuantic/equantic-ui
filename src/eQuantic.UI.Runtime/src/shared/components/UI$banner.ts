import { $VariantValue, Banner, NoticeTheme, VisualNode } from "../runtime-exports";

export function UI$banner(status: $VariantValue, title: VisualNode, content: VisualNode | null = null, style: NoticeTheme | null = null) {
    return new Banner(status, title, content, style);
}

