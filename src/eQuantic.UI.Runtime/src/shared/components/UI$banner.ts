import { $VariantValue, NoticeTheme, VisualNode } from "../runtime-exports";
import { Banner } from "./Banner";
import { Button } from "./Button";

export function UI$banner(status: $VariantValue, title: VisualNode, content: VisualNode | null = null, style: NoticeTheme | null = null, primaryAction: Button | null = null, secondaryAction: Button | null = null, onDismiss: (() => void) | null = null, key: string | null = null) {
    return new Banner(status, title, content, style, primaryAction, secondaryAction, onDismiss, { key: key });
}

