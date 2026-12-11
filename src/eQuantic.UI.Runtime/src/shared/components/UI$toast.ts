import { $VariantValue, NoticeTheme, Toast, VisualNode } from "../runtime-exports";

export function UI$toast(content: VisualNode, status: $VariantValue = 'info', action: VisualNode | null = null, onAction: (() => void) | null = null, style: NoticeTheme | null = null) {
    return new Toast(content, status, action, onAction, style);
}

