import { $VariantValue, NoticeTheme, VisualNode } from "../runtime-exports";
import { Toast } from "./Toast";

export function UI$toast(content: VisualNode, status: $VariantValue = 'info', action: VisualNode | null = null, onAction: (() => void) | null = null, style: NoticeTheme | null = null, key: string | null = null) {
    return new Toast(content, status, action, onAction, style, { key: key });
}

