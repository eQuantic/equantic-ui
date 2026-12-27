import { $IconButtonKindValue, $SizeVariantValue, IconButtonTheme, VisualNode } from "../runtime-exports";
import { IconButton } from "./IconButton";

export function UI$iconButton(icon: VisualNode, label: string, kind: $IconButtonKindValue = 'standard', size: $SizeVariantValue | null = null, onPressed: (() => void) | null = null, style: IconButtonTheme | null = null, selectedIcon: VisualNode | null = null, key: string | null = null) {
    return new IconButton(icon, label, kind, size, onPressed, style, selectedIcon, { key: key });
}

