import { VisualNode } from "../runtime-exports";
import { SheetSurface } from "../sheet-surface-node";

export function UI$sheetSurface(child: VisualNode, model: any, onChanged: (() => void) | null = null, label: string | null = null) {
    return new SheetSurface(child, model, { onChanged: onChanged, label: label });
}

