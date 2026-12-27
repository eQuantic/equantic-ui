import { $ChipKindValue, ChipTheme, VisualNode } from "../runtime-exports";
import { Chip } from "./Chip";

export function UI$chip(child: VisualNode, kind: $ChipKindValue = 'filter', selected: boolean = false, onPressed: (() => void) | null = null, onRemove: (() => void) | null = null, avatar: VisualNode | null = null, style: ChipTheme | null = null, disabled: boolean = false, key: string | null = null) {
    return new Chip(child, kind, selected, onPressed, onRemove, avatar, style, disabled, { key: key });
}

