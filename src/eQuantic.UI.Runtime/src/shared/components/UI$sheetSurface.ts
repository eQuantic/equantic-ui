import { SheetSurface, VisualNode } from "../runtime-exports";

export function UI$sheetSurface(child: VisualNode, model: any, onChanged: (() => void) | null = null, label: string | null = null) {
    return new SheetSurface(child, model, { onChanged: onChanged, label: label });
}

